namespace Uninarok.Networking.Packets
{
    /// <summary>
    /// Packet IDs for PACKETVER 20220406 (Hercules). One constant per implemented packet, named as its doc in
    /// docs/specs/0001-networking-core/Packets. IDs are unique per direction; the generator and a test enforce it.
    /// </summary>
    public static class PacketIds
    {
        // Login server
        public const ushort REQUEST_LOGIN = 0x0064;                  // out
        public const ushort LOGIN_REFUSAL = 0x006A;                  // in
        public const ushort LOGIN_SERVER_NOTICE = 0x0081;            // in
        public const ushort REFUSE_LOGIN_R2 = 0x083E;                // in (rAthena)
        public const ushort ACCEPT_LOGIN = 0x0AC4;                   // in
        public const ushort REFUSE_LOGIN_3 = 0x0B02;                 // in

        // Character server
        public const ushort CHARACTER_SERVER_REQUEST_ENTRY = 0x0065; // out
        public const ushort SELECT_CHARACTER = 0x0066;               // out
        public const ushort CHARACTER_DATA = 0x006B;                 // in
        public const ushort MAP_ENTER_REQUEST_REFUSED = 0x006C;      // in
        public const ushort CHARACTER_CREATION_SUCCESS = 0x0B6F;     // in (0x006D before PACKETVER_MAIN_NUM 20201007)
        public const ushort CHARACTER_CREATION_FAILED = 0x006E;      // in
        public const ushort CHARACTER_SERVER_PING = 0x0187;          // out
        public const ushort CHARACTER_DELETE_RESERVE = 0x0827;       // out
        public const ushort CHARACTER_DELETE_RESERVED = 0x0828;      // in
        public const ushort CHARACTER_DELETE_ACCEPT = 0x0829;        // out
        public const ushort CHARACTER_DELETE_ACCEPTED = 0x082A;      // in
        public const ushort CHARACTER_DELETE_CANCEL = 0x082B;        // out
        public const ushort CHARACTER_DELETE_CANCELLED = 0x082C;     // in
        public const ushort CHARACTER_SLOTS_INFO = 0x082D;           // in
        public const ushort PINCODE_CHECK = 0x08B8;                  // out
        public const ushort PINCODE_LOGINSTATE = 0x08B9;             // in
        public const ushort PINCODE_SETNEW = 0x08BA;                 // out
        public const ushort PINCODE_MAKESTATE = 0x08BB;               // in
        public const ushort PINCODE_CHANGE = 0x08BE;                 // out
        public const ushort PINCODE_EDITSTATE = 0x08BF;               // in
        public const ushort PINCODE_WINDOW_REQUEST = 0x08C5;         // out
        public const ushort CHARACTER_SLOT_MOVE = 0x08D4;            // out
        public const ushort CREATE_CHARACTER = 0x0A39;               // out
        public const ushort MAP_ENTER_REQUEST_ACCEPTED = 0x0AC5;     // in
        public const ushort PINCODE_LOGINSTATE3 = 0x0AE9;             // in
        public const ushort CHARACTER_SLOT_MOVED = 0x0B70;           // in
        public const ushort CHARACTER_PAGE_DATA = 0x0B72;            // in

        // Map server
        public const ushort MAP_ENTRY_REFUSAL = 0x0074;              // in
        public const ushort MAP_LOADED = 0x007D;                     // out
        public const ushort SERVER_HEARTBEAT_RESPONSE = 0x007F;      // in
        public const ushort UNIT_VANISH = 0x0080;                    // in
        public const ushort UNIT_MOVE = 0x0086;                      // in
        public const ushort PLAYER_MOVE = 0x0087;                    // in
        public const ushort UNIT_STOP_MOVE = 0x0088;                 // in
        public const ushort UNIT_ACT = 0x008A;                       // in
        public const ushort OWN_MESSAGE = 0x008E;                    // in
        public const ushort NPC_CLICK = 0x0090;                      // out
        public const ushort MAP_CHANGE = 0x0091;                     // in
        public const ushort UNIT_DIRECTION = 0x009C;                 // in
        public const ushort ITEM_ENTRY = 0x009D;                     // in
        public const ushort ITEM_DISAPPEAR = 0x00A1;                 // in
        public const ushort DROP_ITEM_ACK = 0x00AF;                  // in
        public const ushort PARAMETER_CHANGE = 0x00B0;               // in
        public const ushort RESTART = 0x00B2;                        // out
        public const ushort NPC_DIALOG_TEXT = 0x00B4;                // in
        public const ushort NPC_DIALOG_NEXT = 0x00B5;                // in
        public const ushort NPC_DIALOG_CLOSE = 0x00B6;               // in
        public const ushort NPC_DIALOG_MENU = 0x00B7;                // in
        public const ushort NPC_MENU_CHOICE = 0x00B8;                // out
        public const ushort NPC_NEXT_REQUEST = 0x00B9;               // out
        public const ushort NPC_SHOP_SELECT = 0x00C4;                // in
        public const ushort STORAGE_COUNT = 0x00F2;                  // in
        public const ushort GLOBAL_CHAT = 0x00F3;                    // out
        public const ushort SKILL_LEVEL_UP = 0x010E;                 // in
        public const ushort SKILL_LIST = 0x010F;                     // in
        public const ushort SKILL_REFUSED = 0x0110;                  // in
        public const ushort SKILL_ADD = 0x0111;                      // in
        public const ushort UPGRADE_SKILL = 0x0112;                  // out
        public const ushort SKILL_GROUND = 0x0117;                   // in
        public const ushort STOP_ATTACK = 0x0118;                    // out
        public const ushort SKILL_UNIT_REMOVE = 0x0120;              // in
        public const ushort ATTACK_TOO_FAR = 0x0139;                 // in
        public const ushort ATTACK_RANGE = 0x013A;                   // in
        public const ushort ACTION_FAILURE = 0x013B;                 // in
        public const ushort NPC_INPUT_NUMBER = 0x0142;               // in
        public const ushort NPC_NUMBER_ANSWER = 0x0143;              // out
        public const ushort NPC_CLOSE_REQUEST = 0x0146;              // out
        public const ushort ITEM_SKILL = 0x0147;                     // in
        public const ushort RESURRECTION = 0x0148;                   // in
        public const ushort IDENTIFY_LIST = 0x0177;                  // in
        public const ushort IDENTIFY_SELECT = 0x0178;                 // out
        public const ushort IDENTIFY_ACK = 0x0179;                   // in
        public const ushort STORAGE_CLOSE_REQUEST = 0x0193;          // out
        public const ushort STATUS_CHANGE_END = 0x0196;              // in
        public const ushort NPC_ILLUSTRATION = 0x01B3;               // in
        public const ushort SKILL_CAST_CANCEL = 0x01B9;              // in
        public const ushort USE_ITEM_ACK = 0x01C8;                   // in
        public const ushort NPC_INPUT_TEXT = 0x01D4;                 // in
        public const ushort NPC_TEXT_ANSWER = 0x01D5;                // out
        public const ushort UNIT_LOOK_CHANGE = 0x01D7;               // in
        public const ushort SKILL_DAMAGE = 0x01DE;                   // in
        public const ushort UNIT_SLIDE = 0x01FF;                     // in
        public const ushort MAP_ENTRY_ACCEPTANCE = 0x0283;           // in
        public const ushort AUTHENTICATION_ACCEPTED = 0x02EB;        // in
        public const ushort PROGRESS_BAR = 0x02F0;                   // in
        public const ushort PROGRESS_DONE = 0x02F1;                  // out
        public const ushort PROGRESS_CANCEL = 0x02F2;                // in
        public const ushort REQUEST_MOVE = 0x035F;                   // out
        public const ushort HEARTBEAT_REQUEST = 0x0360;              // out
        public const ushort CHANGE_DIRECTION = 0x0361;               // out
        public const ushort PICKUP_ITEM = 0x0362;                    // out
        public const ushort DROP_ITEM = 0x0363;                      // out
        public const ushort USE_SKILL_TO_POS = 0x0366;               // out
        public const ushort REQUEST_UNIT_NAME = 0x0368;              // out
        public const ushort REQUEST_ENTER_MAP = 0x0436;              // out
        public const ushort REQUEST_ACT = 0x0437;                    // out
        public const ushort USE_SKILL_TO_ID = 0x0438;                // out
        public const ushort USE_ITEM = 0x0439;                        // out
        public const ushort SKILL_COOLDOWN = 0x043D;                 // in
        public const ushort SKILL_REMOVE = 0x0441;                   // in
        public const ushort SKILL_UPDATE = 0x07E1;                   // in
        public const ushort ITEM_DELETE = 0x07FA;                    // in
        public const ushort DAMAGE = 0x08C8;                         // in
        public const ushort UNIT_SNAP = 0x08D2;                      // in
        public const ushort NPC_DIALOG_CLEAR = 0x08D6;               // in
        public const ushort MOVE_ITEM_FAVORITE = 0x0907;              // out
        public const ushort ITEM_FAVORITE_ACK = 0x0908;              // in
        public const ushort STATUS_CHANGE = 0x0983;                  // in
        public const ushort EQUIP_ITEM = 0x0998;                      // out
        public const ushort EQUIP_ITEM_ACK = 0x0999;                 // in
        public const ushort UNEQUIP_ITEM_ACK = 0x099A;               // in
        public const ushort SKILL_UNIT_ENTRY = 0x09CA;               // in
        public const ushort SKILL_NO_DAMAGE = 0x09CB;                // in
        public const ushort UNIT_MOVE_ENTRY = 0x09FD;                // in
        public const ushort UNIT_NEW_ENTRY = 0x09FE;                 // in
        public const ushort UNIT_STAND_ENTRY = 0x09FF;               // in
        public const ushort UNIT_NAME_ACK = 0x0A30;                  // in
        public const ushort ONECLICK_IDENTIFY = 0x0A35;               // out
        public const ushort MAP_SERVER_CHANGE = 0x0AC7;              // in
        public const ushort LONG_PARAMETER_CHANGE = 0x0ACB;          // in
        public const ushort EXP_GAIN = 0x0ACC;                       // in
        public const ushort ITEM_FALL_ENTRY = 0x0ADD;                // in
        public const ushort OVERWEIGHT_PERCENT_INFO = 0x0ADE;        // in
        public const ushort UNIT_NAME_ACK_NPC = 0x0ADF;              // in
        public const ushort INVENTORY_START = 0x0B08;                // in
        public const ushort INVENTORY_LIST_NORMAL = 0x0B09;          // in
        public const ushort INVENTORY_END = 0x0B0B;                  // in
        public const ushort INVENTORY_EXPANSION_INFO = 0x0B18;       // in
        public const ushort SKILL_CAST = 0x0B1A;                     // in
        public const ushort HOTKEY_LIST = 0x0B20;                    // in
        public const ushort HOTKEY_CHANGE = 0x0B21;                  // out
        public const ushort INVENTORY_LIST_EQUIP = 0x0B39;           // in
        public const ushort ITEM_PICKUP_ACK = 0x0B41;                // in
    }
}
