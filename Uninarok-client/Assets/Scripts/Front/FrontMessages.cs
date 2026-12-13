using Uninarok.ClientData;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Managers;

namespace Uninarok.Front
{
    // SPEC-0023 FR-4, FR-18; PLAN-0023 4.8. Textos dos avisos: id da msgstringtable quando há um; sem id, sem
    // tabela ou com o id ausente, o texto fixo.
    public static class FrontMessages
    {
        const int NoId = -1;

        public static string ForFailure(FlowFailure failure, ClientMessageTable table)
        {
            ServerReason reason = failure.Reason;
            switch (reason.Source)
            {
                case ReasonSource.ServerNotice:
                    return ForServerNotice(reason.Code, table);
                case ReasonSource.LoginRefusal:
                    return ForLoginRefusal(reason, table);
                case ReasonSource.CharacterRefusal:
                    // Os servidores só enviam 0 ("rejected from server") no 0x006C.
                    return Text(table, reason.Code == 0 ? 9 : NoId, "O servidor de personagens recusou a conexão.");
            }

            switch (failure.Code)
            {
                case FailureCode.ConnectFailed:
                case FailureCode.ConnectTimeout:
                    return Text(table, 1, "Não foi possível conectar ao servidor.");
                case FailureCode.RemoteClosed:
                    return Text(table, 3, "A conexão com o servidor foi perdida.");
                case FailureCode.LoginRefused:
                    return Text(table, 9, "Acesso negado.");
                case FailureCode.ReplyTimeout:
                    return "O servidor não respondeu a tempo.";
                case FailureCode.ProtocolFault:
                    return "O servidor enviou uma resposta inesperada.";
                case FailureCode.TransportError:
                    return "Erro de rede na comunicação com o servidor.";
                case FailureCode.MapRefused:
                    return "O servidor de mapa recusou a entrada.";
                default:
                    return "A conexão foi encerrada.";
            }
        }

        public static string ForCreation(byte code, ClientMessageTable table)
        {
            switch (code)
            {
                case 0x00: return Text(table, 10, "Já existe um personagem com este nome.");
                case 0x01: return Text(table, 298, "Você é menor de idade.");
                case 0x02: return "O nome tem símbolos não permitidos.";
                case 0x03: return "Este slot de personagem não está liberado.";
                default: return Text(table, 11, "Criação de personagem negada.");
            }
        }

        // Resultados de 0x0828, 0x082A e 0x082C; o mesmo número muda de sentido conforme o pedido. Os ids
        // 1816 a 1822 são os 0x718 a 0x71E citados no char.cpp.
        public static string ForDelete(CharacterRequest request, int result, ClientMessageTable table)
        {
            switch (request, result)
            {
                case (CharacterRequest.Delete, 3):
                case (CharacterRequest.CancelDelete, 2):
                case (CharacterRequest.ConfirmDelete, 3):
                    return Text(table, 1817, "Erro no banco de dados do servidor.");
                case (CharacterRequest.Delete, 4):
                    return Text(table, 1818, "Saia do clã para excluir o personagem.");
                case (CharacterRequest.Delete, 5):
                    return Text(table, 1819, "Saia do grupo para excluir o personagem.");
                case (CharacterRequest.ConfirmDelete, 2):
                    return Text(table, 1820, "As configurações do servidor não permitem excluir o personagem.");
                case (CharacterRequest.ConfirmDelete, 4):
                    return Text(table, 1821, "Ainda não é possível excluir o personagem.");
                case (CharacterRequest.ConfirmDelete, 5):
                    return Text(table, 1822, "A data de nascimento não confere.");
                default:
                    return Text(table, 1816, "Ocorreu um erro.");
            }
        }

        // Resultado do 0x0B70; o servidor não diz o motivo e não há id conhecido na msgstringtable.
        public static string ForMove(int result, ClientMessageTable table) =>
            Text(table, NoId, "Não foi possível trocar o personagem de slot.");

        public static string ForPin(PinError error, ClientMessageTable table)
        {
            switch (error)
            {
                case PinError.None: return string.Empty;
                case PinError.Wrong: return Text(table, 1892, "PIN incorreto, tente novamente.");
                case PinError.Weak: return Text(table, 1896, "PIN inválido. Não use sequências nem números repetidos.");
                case PinError.Duplicated: return "PIN repetido. Escolha outro.";
                case PinError.PersonalNumber: return Text(table, 1897, "Não use um número pessoal como PIN.");
                default: return "Não foi possível concluir a operação com o PIN.";
            }
        }

        // Ids do comentário de clif_authfail_fd (0x0081).
        static string ForServerNotice(int code, ClientMessageTable table)
        {
            switch (code)
            {
                case 1: return Text(table, 4, "Servidor fechado.");
                case 2: return Text(table, 5, "Alguém já está usando esta conta.");
                case 3: return Text(table, 241, "Desconectado por atraso na comunicação com o servidor.");
                case 4: return Text(table, 264, "Servidor cheio.");
                case 5: return Text(table, 305, "Você é menor de idade e não pode entrar neste servidor.");
                case 8: return Text(table, 441, "O servidor ainda reconhece seu último login. Tente em alguns minutos.");
                case 9: return Text(table, 529, "Há conexões demais a partir deste endereço.");
                case 10: return Text(table, 530, "O tempo de acesso da conta acabou.");
                case 15: return Text(table, 579, "Você foi desconectado pela equipe do jogo.");
                default: return Text(table, 3, "A conexão com o servidor foi perdida.");
            }
        }

        static string ForLoginRefusal(in ServerReason reason, ClientMessageTable table)
        {
            switch (reason.Code)
            {
                case 0: return Text(table, 6, "Conta não registrada.");
                case 1: return Text(table, 7, "Senha incorreta. Tente novamente.");
                case 2: return Text(table, 8, "Esta conta expirou.");
                case 3: return Text(table, 3, "O servidor recusou a conexão.");
                case 4: return Text(table, 266, "E-mail não confirmado ou conta bloqueada.");
                case 5: return Text(table, 310, "A versão do cliente está desatualizada.");
                case 6:
                    // A mensagem do cliente traz "%s" no lugar da data.
                    return Text(table, 449, "Seu acesso está bloqueado até %s.").Replace("%s", reason.Date.ToString());
                default: return Text(table, 9, "Acesso negado.");
            }
        }

        static string Text(ClientMessageTable table, int id, string fallback) =>
            table != null && table.TryGet(id, out string text) ? text : fallback;
    }
}
