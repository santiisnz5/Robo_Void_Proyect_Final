using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public static class VoxelPalette
    {
        public static readonly Color32 Floor = Hex(0x181C26), Grid = Hex(0x232938),
            Wall = Hex(0x364156), WallTrim = Hex(0x556482),
            Robot = Hex(0xFF9F1C), Panels = Hex(0xEAEAEA), Joints = Hex(0x2B2D42), Visor = Hex(0x00F5D4),
            Metal = Hex(0xE0E6ED), Nut = Hex(0xFFD166), Saw = Hex(0x00BBF9), Coil = Hex(0x72EFDD), Missile = Hex(0xFF5400),
            Enemy = Hex(0x2B232C), EnemyCore = Hex(0xFF2A54), Elite = Hex(0xFF6B35), Overload = Hex(0xFF0055),
            Experience = Hex(0x80FFDB), Terminal = Hex(0x1D3557), TerminalScreen = Hex(0x06D6A0), TerminalGlass = Hex(0x0B2E1D),
            PortalFrame = Hex(0x240046), PortalVortex = Hex(0x9B5DE5), PortalCore = Hex(0xF15BB5),
            FactoryRed = Hex(0xFF3030), FactoryRedFog = Hex(0x2A080B),
            Common = Hex(0xCFD8DC), Uncommon = Hex(0x00E676), Epic = Hex(0xAA00FF), Legendary = Hex(0xFFB703);

        private static Color32 Hex(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}

