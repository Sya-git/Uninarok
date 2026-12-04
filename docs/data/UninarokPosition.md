# UninarokPosition

| | |
|---|---|
| **Kind** | `readonly struct` (dados de pacote compartilhados) |
| **Namespace** | `Uninarok.Networking.Data` |
| **Wire size** | 3 bytes (`UninarokPosition.WireSize`) |
| **Hercules** | `WBUFPOS` / `RBUFPOS` em `src/map/clif.cpp` |
| **Used by** | `AUTHENTICATION_ACCEPTED` (0x02EB). Futuro: pacotes de unidade idle/spawn (`packet_idle_unit`, `packet_spawn_unit`) |

**Description:** Posição de tile mais direção de olhar, empacotadas em 3 bytes. Usada sempre que um pacote carrega uma única posição com direção. Isto **não** é o par de movimento de 6 bytes (origem e destino, `WBUFPOS2`). Esse é um tipo futuro separado (`UninarokMoveData`).

## Fields

| Field | C# type | Range | Description |
|---|---|---|---|
| X | `ushort` | 0–1023 | X do tile (10 bits). |
| Y | `ushort` | 0–1023 | Y do tile (10 bits). |
| Direction | `UninarokDirection` (enum `byte`) | 0–15 no fio, 0–7 usados | Direção de olhar (4 bits). |

`UninarokDirection`: `0` North, `1` NorthWest, `2` West, `3` SouthWest, `4` South, `5` SouthEast, `6` East, `7` NorthEast. Os valores 8–15 são legais no fio; são mantidos como estão, não rejeitados.

A **direção do sprite** (a do ACT, índice da ação = `animação × 8 + direção`) **não** é este valor: o ACT conta no sentido horário a partir da frente (0 frente/sul, 1 sudoeste, 2 oeste, 3 noroeste, 4 norte, 5 nordeste, 6 leste, 7 sudeste), a rede no sentido anti-horário a partir do norte. Na câmera padrão (olhando para o norte, giro 0):

```
shown = (4 - network) mod 8                      offset 4, turning sign -1
shown = (4 - network - cameraSector) mod 8       with the camera turned (SPEC-0009 FR-6)
cameraSector = floor((turn + 22.5) / 45) mod 8   turn in degrees, Unity yaw (90 = looking east)
```

Evidência (SPEC-0009 T0.3, 2026-11-22):

| Direction | Network (Hercules) | Sprite (tabela e imagens do cliente) | `(4 - network) mod 8` |
|---|---|---|---|
| South | 4 (`dirx[4] = 0, diry[4] = -1`) | 0 `FRONT` | 0 |
| South-west | 3 (`-1, -1`) | 1 `FRONTLEFT` | 1 |
| West | 2 (`-1, 0`) | 2 `LEFT` | 2 |
| North | 0 (`0, 1`) | 4 `BACK` | 4 |
| East | 6 (`1, 0`) | 6 `RIGHT` | 6 |

Fontes: Hercules 2026.09 `src/map/unit.cpp` (`dirx`, `diry`: o significado do próprio servidor para o valor que ele põe no pacote) e o `offsetitempos.lub` do cliente (`OffsetItemPos.Direction`), além das imagens de corpo importadas. Não foi feita uma captura ao vivo ao lado do cliente original (não há cliente do lado do implementador); o dono a vê na SPEC-0009 T6.4/T8.1.

## Wire layout (empacotado em bits, 3 bytes)

```
byte 0: XXXXXXXX            X bits 9..2
byte 1: XXYYYYYY            X bits 1..0, Y bits 9..4
byte 2: YYYYDDDD            Y bits 3..0, direction bits 3..0
```

Codificação / decodificação (idêntica ao Hercules):

```
p[0] = x >> 2
p[1] = ((x << 6) | ((y >> 4) & 0x3F)) & 0xFF
p[2] = ((y << 4) | (dir & 0x0F)) & 0xFF

x   = (p[0] << 2) | (p[1] >> 6)
y   = ((p[1] & 0x3F) << 4) | (p[2] >> 4)
dir = p[2] & 0x0F
```

## API

```csharp
namespace Uninarok.Networking.Data
{
    public readonly struct UninarokPosition
    {
        public const int WireSize = 3;
        public readonly ushort X;
        public readonly ushort Y;
        public readonly UninarokDirection Direction;

        public UninarokPosition(ushort x, ushort y, UninarokDirection direction);
        public static UninarokPosition Read(ref PacketReader r);   // consome exatamente 3 bytes
        public void Write(ref PacketWriter w);                      // escreve exatamente 3 bytes
    }
}
```

- `Read` nunca lança exceção para quaisquer 3 bytes (todo padrão de bits é válido). Lança `PacketFormatException` apenas se restarem menos de 3 bytes.
- `Write` mascara valores fora da faixa (`X`/`Y` para 10 bits, `Direction` para 4 bits), como o Hercules. Nunca lança exceção.
- Sem alocação. Fica em `Runtime/Data` (assembly `Uninarok.Networking`, seção 3 do plan).

## Test vectors

| Bytes | X | Y | Direction |
|---|---:|---:|---|
| `25 8C 84` | 150 | 200 | 4 (South) |
| `00 00 00` | 0 | 0 | 0 (North) |
| `FF FF FF` | 1023 | 1023 | 15 |
| `00 40 01` | 1 | 0 | 1 (NorthWest) |

Testes: decodificar cada vetor; encode(decode(bytes)) == bytes; `Write` de X = 1024 é igual a `Write` de X = 0.
