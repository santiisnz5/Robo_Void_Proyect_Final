using System.Collections.Generic;
using UnityEngine;

namespace RobotSurvivor.Prototype
{
    internal sealed class HudPixelArt
    {
        private const int Size = 32;
        private const int StrengthOffset = 32, ItemOffset = 64, PortraitOffset = 128;
        private static readonly Color32 Outline = new Color32(12, 17, 27, 255);
        private static readonly Color32 Steel = new Color32(154, 174, 187, 255);
        private static readonly Color32 Light = new Color32(219, 232, 239, 255);
        private static readonly Color32 Dark = new Color32(62, 77, 95, 255);
        private static readonly Color32 Gold = new Color32(241, 172, 49, 255);
        private static readonly Color32 Cyan = new Color32(87, 229, 253, 255);
        private static readonly Color32 Green = new Color32(114, 239, 92, 255);
        private static readonly Color32 Red = new Color32(255, 78, 91, 255);
        private readonly Dictionary<int, Texture2D> textures = new Dictionary<int, Texture2D>();
        private readonly Color32[] pixels = new Color32[Size * Size];

        public Texture2D Portrait(RobotChassisId id) => Get(PortraitOffset + (int)id);
        public Texture2D Weapon(WeaponId id) => Get((int)id);
        public Texture2D Strength(StrengthId id) => Get(StrengthOffset + (int)id);
        public Texture2D Item(ItemEffect effect) => Get(ItemOffset + (int)effect);

        private Texture2D Get(int id)
        {
            if (textures.TryGetValue(id, out var texture)) return texture;
            System.Array.Clear(pixels, 0, pixels.Length);
            if (id >= PortraitOffset) DrawPortrait((RobotChassisId)(id - PortraitOffset));
            else if (id >= ItemOffset) DrawItem((ItemEffect)(id - ItemOffset));
            else if (id >= StrengthOffset) DrawStrength((StrengthId)(id - StrengthOffset));
            else DrawWeapon((WeaponId)id);
            texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "Icono HUD " + id, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            textures.Add(id, texture);
            return texture;
        }

        private void DrawPortrait(RobotChassisId id)
        {
            if (id == RobotChassisId.BioCore)
            {
                DrawBioCorePortrait();
                return;
            }
            if (id == RobotChassisId.Azel)
            {
                DrawAzelPortrait();
                return;
            }
            if (id == RobotChassisId.TeslaV)
            {
                DrawTeslaPortrait();
                return;
            }
            if (id == RobotChassisId.AeroX)
            {
                DrawAeroPortrait();
                return;
            }
            bool pyros = id == RobotChassisId.Pyros;
            Color32 glow = pyros ? PyrosVoxelModels.Flame : Cyan;
            bool original = id == RobotChassisId.Centinela;
            Color32 armor = original ? Gold : RobotChassis.Get(id).Armor;
            Color32 highlight = original ? LightGold() : (Color32)Color.Lerp(armor, Color.white, .32f);
            Color32 shadow = original ? new Color32(164, 94, 26, 255) : (Color32)Color.Lerp(armor, Outline, .46f);
            Box(2, 23, 27, 9, Outline);
            Box(4, 24, 24, 8, armor);
            Box(5, 26, 19, 6, shadow);
            Box(8, 7, 20, 19, Outline);
            Box(10, 6, 15, 17, armor);
            Box(8, 9, 5, 14, original ? new Color32(172, 104, 29, 255) : shadow);
            Box(12, 5, 11, 3, highlight);
            Box(13, 9, 13, 3, highlight);
            Box(13, 13, 15, 8, Dark);
            Box(15, 14, 13, 5, glow);
            Box(17, 14, 11, 2, Light);
            Box(11, 20, 5, 5, Dark);
            Box(17, 22, 9, 3, armor);
            Box(20, 28, 5, 4, glow);
        }

        private void DrawBioCorePortrait()
        {
            var reactor = BioCoreVoxelModels.ReactorGreen;
            Box(2, 21, 28, 11, Outline); Box(3, 23, 26, 9, Dark);
            Box(3, 22, 7, 6, Green); Box(22, 22, 7, 6, Green);
            Box(8, 7, 16, 15, Outline); Box(9, 8, 14, 12, Dark);
            Box(11, 5, 10, 5, Steel); Box(10, 13, 4, 3, reactor); Box(18, 13, 4, 3, reactor);
            Box(14, 17, 4, 2, Green); Box(11, 23, 10, 8, Outline);
            Box(13, 24, 6, 6, reactor); Box(14, 25, 4, 4, Light);
        }

        private void DrawAzelPortrait()
        {
            var blue = AzelVoxelModels.Cobalt;
            Box(4, 24, 24, 8, Outline); Box(5, 25, 22, 6, blue);
            Box(10, 24, 12, 3, Light); Box(13, 28, 7, 3, Light);
            Box(7, 5, 5, 8, Outline); Box(8, 5, 2, 7, Light);
            Box(21, 2, 5, 12, Outline); Box(22, 3, 2, 9, Light);
            Box(7, 11, 18, 13, Outline); Box(8, 10, 16, 12, blue);
            Box(10, 10, 12, 2, new Color32(90, 154, 255, 255));
            Box(9, 19, 4, 4, Light); Box(20, 18, 4, 5, Light);
            Box(8, 14, 16, 3, AzelVoxelModels.Cyan); Box(13, 17, 7, 2, AzelVoxelModels.Cyan);
        }

        private void DrawTeslaPortrait()
        {
            var energy = TeslaVVoxelModels.Energy;
            Box(1, 9, 9, 2, energy); Box(1, 11, 2, 9, energy);
            Box(8, 11, 2, 9, energy); Box(3, 20, 5, 2, energy);
            Box(5, 23, 25, 9, Outline); Box(5, 23, 7, 6, Gold);
            Box(12, 23, 17, 8, Dark); Box(22, 24, 6, 3, Gold);
            Box(24, 10, 6, 2, energy); Box(26, 12, 2, 4, energy); Box(24, 16, 6, 2, energy);
            Box(10, 5, 15, 18, Outline); Box(11, 5, 13, 6, Dark);
            Box(11, 11, 2, 10, Steel); Box(19, 10, 3, 12, Light);
            Box(22, 11, 2, 7, Gold); Box(13, 14, 6, 2, energy);
            Box(14, 27, 4, 2, energy); Box(14, 30, 4, 2, energy);
        }

        private void DrawAeroPortrait()
        {
            Color32 amber = AeroXVoxelModels.Amber;
            Box(2, 17, 4, 11, Outline); Box(26, 16, 4, 12, Outline);
            Box(3, 18, 3, 8, Steel); Box(26, 17, 3, 9, Light);
            Box(5, 23, 22, 9, Outline); Box(6, 24, 20, 8, amber);
            Box(5, 24, 6, 5, Light); Box(22, 24, 6, 5, Light);
            Box(9, 5, 4, 9, Outline); Box(20, 2, 4, 12, Outline);
            Box(10, 6, 2, 7, amber); Box(21, 3, 2, 11, amber);
            Box(7, 11, 18, 14, Outline); Box(9, 10, 14, 14, amber);
            Box(11, 10, 11, 2, LightGold()); Box(9, 22, 14, 2, Light);
            Box(8, 14, 16, 5, Dark); Box(9, 15, 14, 3, Cyan);
            Box(13, 18, 7, 2, Cyan); Box(11, 15, 11, 1, Light);
            Box(13, 25, 7, 2, Light);
        }

        private void DrawWeapon(WeaponId id)
        {
            Color32 accent = ArsenalCatalog.Color(id);
            switch (id)
            {
                case WeaponId.NutGun:
                    Box(4, 8, 14, 19, Outline); Box(6, 10, 10, 15, Gold);
                    Box(9, 7, 8, 9, Steel); Box(11, 9, 4, 5, Dark);
                    Box(14, 12, 15, 13, Outline); Box(16, 14, 12, 9, Steel);
                    Box(23, 14, 5, 9, Dark); Box(25, 16, 4, 5, Outline);
                    Box(7, 18, 7, 3, LightGold());
                    break;
                case WeaponId.OrbitalSaw:
                    Gear(Cyan, Steel);
                    break;
                case WeaponId.ElectricCoil:
                    ChipBase();
                    for (int y = 11; y < 24; y += 3) { Box(12, y, 8, 2, accent); Box(14, y + 2, 4, 1, Cyan); }
                    Bolt(5, 5, Cyan); Bolt(19, 3, Cyan); Box(13, 8, 6, 3, Light);
                    break;
                case WeaponId.HomingMissiles:
                    Rocket(8, 20); Rocket(17, 25);
                    break;
                case WeaponId.RicochetDisc:
                    Gear(accent, Dark); Disk(16, 16, 3, Light);
                    break;
                case WeaponId.PneumaticNailer:
                    Box(5, 11, 21, 10, Outline); Box(6, 12, 16, 7, accent);
                    Box(11, 20, 5, 6, Dark); Box(23, 13, 6, 4, Light);
                    Box(6, 9, 10, 3, Steel);
                    break;
                case WeaponId.AcidMortar:
                    Battery(accent); Box(4, 23, 4, 4, Green); Box(25, 8, 3, 3, Green);
                    break;
                case WeaponId.GravityPulse:
                    Disk(16, 16, 12, accent); Disk(16, 16, 9, Dark);
                    Disk(16, 16, 6, Light); Disk(16, 16, 3, accent);
                    break;
                case WeaponId.IndustrialLaser:
                    Box(3, 12, 14, 9, Steel); Box(7, 15, 6, 3, Dark);
                    Box(15, 15, 15, 4, accent); Box(16, 16, 14, 1, Light);
                    break;
                case WeaponId.PlasmaRadiator:
                    Box(4, 12, 14, 10, Dark); Box(5, 13, 8, 6, Steel);
                    Bolt(15, 8, accent); Box(21, 9, 5, 6, Gold); Box(23, 20, 4, 5, Red);
                    break;
                case WeaponId.MicroDroneBay:
                    Disk(7, 11, 5, Steel); Disk(25, 11, 5, Steel);
                    Box(6, 12, 20, 3, Dark); Box(10, 13, 12, 11, Steel);
                    Box(12, 16, 8, 4, accent); Box(14, 17, 4, 2, Light);
                    break;
                case WeaponId.MagneticMineLayer:
                    Disk(16, 19, 12, Dark); Disk(16, 15, 10, Steel);
                    Disk(16, 14, 6, Outline); Disk(16, 13, 4, accent);
                    break;
                case WeaponId.WindNeedler:
                    Line(6, 19, 23, 4, 2, Steel); Line(12, 25, 29, 10, 2, accent);
                    Line(4, 25, 10, 20, 1, accent); Line(11, 28, 17, 22, 1, Gold);
                    break;
                case WeaponId.InductionNet:
                    Disk(7, 18, 5, Steel); Disk(24, 18, 5, Steel);
                    Line(7, 17, 15, 7, 1, accent); Line(15, 7, 24, 17, 1, accent);
                    Line(7, 18, 24, 18, 1, Cyan); Disk(15, 8, 4, Light);
                    break;
                case WeaponId.SlagCannon:
                    Box(4, 12, 16, 11, Steel); Box(6, 14, 9, 7, Dark);
                    Box(17, 9, 8, 17, Outline); Box(19, 12, 6, 12, accent);
                    Box(26, 14, 4, 5, Gold); Box(25, 8, 3, 3, Red);
                    break;
                case WeaponId.CobaltStinger:
                    Line(4, 25, 25, 7, 2, Steel); Line(10, 23, 28, 6, 1, accent);
                    Box(10, 15, 8, 4, Dark); Box(23, 6, 5, 2, Light);
                    break;
                case WeaponId.IsotopeEmitter:
                    Disk(16, 16, 12, accent); Disk(16, 16, 9, Outline); Disk(16, 16, 6, Steel);
                    Disk(16, 16, 4, accent); Box(3, 14, 3, 4, Light); Box(26, 14, 3, 4, Light);
                    break;
            }
        }

        private void DrawStrength(StrengthId id)
        {
            switch (id)
            {
                case StrengthId.Health: Heart(Red); break;
                case StrengthId.Damage: Sword(); break;
                case StrengthId.Armor: Shield(Cyan); break;
                case StrengthId.Movement:
                    Box(7, 5, 13, 20, Outline); Box(9, 7, 9, 16, new Color32(168, 108, 61, 255));
                    Box(8, 21, 19, 6, Outline); Box(10, 21, 15, 4, Gold);
                    Box(9, 9, 9, 3, LightGold()); Box(15, 14, 4, 2, Gold); Box(17, 17, 4, 2, Gold);
                    break;
                case StrengthId.AttackRate: Bolt(8, 4, Gold); break;
                case StrengthId.Projectiles: Rocket(8, 20); Rocket(17, 25); break;
                case StrengthId.Lifesteal: Heart(new Color32(223, 109, 243, 255)); Box(14, 13, 4, 11, Light); Box(10, 16, 12, 4, Light); break;
                case StrengthId.Precision:
                    Disk(16, 16, 11, Gold); Disk(16, 16, 8, Outline); Disk(16, 16, 3, Cyan);
                    Box(14, 3, 4, 8, Light); Box(14, 22, 4, 8, Light); Box(3, 14, 8, 4, Light); Box(22, 14, 8, 4, Light);
                    break;
                case StrengthId.Range:
                    Box(6, 13, 21, 6, Outline); Box(6, 14, 21, 4, Cyan);
                    Line(4, 16, 11, 9, 1, Light); Line(4, 16, 11, 23, 1, Light);
                    Line(27, 16, 20, 9, 1, Light); Line(27, 16, 20, 23, 1, Light);
                    break;
                case StrengthId.Area:
                    Disk(16, 16, 12, Cyan); Disk(16, 16, 9, Outline);
                    Disk(16, 16, 7, Cyan); Disk(16, 16, 4, Outline); Disk(16, 16, 2, Light);
                    break;
                case StrengthId.DodgeRecovery:
                    Line(6, 8, 14, 16, 2, Gold); Line(14, 16, 6, 24, 2, Gold);
                    Line(17, 8, 25, 16, 2, Cyan); Line(25, 16, 17, 24, 2, Cyan);
                    break;
                case StrengthId.Regeneration:
                    Heart(Green); Box(14, 13, 4, 11, Light); Box(10, 16, 12, 4, Light);
                    break;
                case StrengthId.Magnetism:
                    Box(6, 6, 6, 20, Red); Box(20, 6, 6, 20, Cyan); Box(8, 22, 16, 6, Steel);
                    Box(6, 6, 6, 5, Light); Box(20, 6, 6, 5, Light); Disk(16, 13, 3, Green);
                    break;
            }
        }

        private void DrawItem(ItemEffect effect)
        {
            switch (effect)
            {
                case ItemEffect.Health: Gear(Steel, Light); break;
                case ItemEffect.PickupRange: Chip(Gold, Dark); break;
                case ItemEffect.Movement: Chip(Green, Green); break;
                case ItemEffect.AttackRate: Battery(Cyan); break;
                case ItemEffect.Damage: Battery(new Color32(194, 127, 249, 255)); Bolt(11, 8, Gold); break;
                case ItemEffect.Projectiles: Battery(Green); break;
                case ItemEffect.Lifesteal: Battery(Gold); Bolt(11, 8, Gold); break;
                case ItemEffect.Reactor: Chip(Cyan, Green); break;
                case ItemEffect.Armor: Shield(Steel); break;
                case ItemEffect.Regeneration: Chip(Green, Green); Box(14, 10, 4, 12, Light); Box(10, 14, 12, 4, Light); break;
                case ItemEffect.StaticShock: Bolt(8, 4, Cyan); break;
                case ItemEffect.Shield: Shield(new Color32(189, 126, 245, 255)); break;
                case ItemEffect.Precision: DrawStrength(StrengthId.Precision); break;
                case ItemEffect.Range: DrawStrength(StrengthId.Range); break;
                case ItemEffect.Area: DrawStrength(StrengthId.Area); break;
                case ItemEffect.DodgeRecovery: DrawStrength(StrengthId.DodgeRecovery); break;
                case ItemEffect.JumpHeight:
                    Box(13, 13, 6, 15, Green); Line(7, 15, 16, 6, 2, Light); Line(16, 6, 25, 15, 2, Light);
                    break;
                case ItemEffect.ArmorPenetration:
                    Shield(Steel); Line(6, 24, 23, 7, 2, Gold);
                    Box(18, 6, 7, 4, Light); Box(22, 8, 4, 7, Light);
                    break;
                case ItemEffect.ProjectileProtection:
                    Shield(Green); Box(9, 13, 14, 5, Dark); Line(10, 19, 22, 10, 1, Light);
                    break;
                case ItemEffect.ProjectileSpeed:
                    Rocket(15, 17); Box(6, 19, 8, 2, Cyan); Box(4, 24, 7, 2, Green);
                    break;
                default: Chip(Steel, Cyan); break;
            }
        }

        private void Gear(Color32 rim, Color32 face)
        {
            Disk(16, 16, 11, Outline);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6;
                Box(14 + Mathf.RoundToInt(Mathf.Cos(a) * 10), 14 + Mathf.RoundToInt(Mathf.Sin(a) * 10), 4, 4, rim);
            }
            Disk(16, 16, 10, rim); Disk(16, 16, 8, face);
            Disk(16, 16, 5, Dark); Disk(16, 16, 3, Outline);
            Box(15, 13, 3, 1, Light);
        }

        private void Heart(Color32 color)
        {
            Disk(10, 12, 6, Outline); Disk(21, 12, 6, Outline);
            Disk(10, 12, 5, color); Disk(21, 12, 5, color);
            for (int y = 13; y < 28; y++)
            {
                int half = Mathf.Min(11, 28 - y);
                Box(16 - half, y, half * 2, 1, Outline);
                Box(17 - half, y, half * 2 - 2, 1, color);
            }
            Box(7, 9, 4, 2, Light);
        }

        private void Shield(Color32 color)
        {
            for (int y = 5; y < 28; y++)
            {
                int half = Mathf.Min(10, 28 - y);
                Box(16 - half, y, half * 2, 1, Outline);
                Box(17 - half, y, half * 2 - 2, 1, Steel);
                if (y > 6 && y < 26) Box(19 - half, y, half * 2 - 6, 1, color);
            }
            Box(11, 9, 2, 9, Light);
        }

        private void Sword()
        {
            Line(8, 24, 25, 7, 3, Outline); Line(10, 22, 25, 7, 2, Steel);
            Line(12, 19, 25, 6, 1, Light); Line(7, 17, 15, 25, 2, Gold);
            Line(5, 28, 10, 23, 2, Gold);
        }

        private void Bolt(int x, int y, Color32 color)
        {
            Line(x + 13, y, x + 5, y + 11, 2, Outline);
            Line(x + 5, y + 11, x + 11, y + 11, 2, Outline);
            Line(x + 11, y + 11, x + 3, y + 21, 2, Outline);
            Line(x + 13, y, x + 5, y + 11, 1, color);
            Line(x + 5, y + 11, x + 11, y + 11, 1, color);
            Line(x + 11, y + 11, x + 3, y + 21, 1, color);
        }

        private void Rocket(int x, int y)
        {
            Line(x - 2, y + 2, x + 9, y - 9, 3, Outline);
            Line(x, y, x + 8, y - 8, 2, Steel); Line(x + 6, y - 6, x + 10, y - 10, 2, Red);
            Line(x - 4, y + 5, x - 1, y + 2, 1, Gold);
        }

        private void ChipBase()
        {
            Box(7, 24, 18, 5, Outline); Box(9, 25, 14, 2, Steel);
        }

        private void Chip(Color32 frame, Color32 core)
        {
            for (int i = 8; i <= 23; i += 4)
            {
                Box(i, 4, 2, 24, Steel); Box(4, i, 24, 2, Steel);
            }
            Box(6, 6, 20, 20, Outline); Box(8, 8, 16, 16, frame);
            Box(10, 10, 12, 12, Dark); Box(12, 12, 8, 8, core); Box(12, 12, 8, 2, Light);
        }

        private void Battery(Color32 color)
        {
            Line(9, 23, 22, 9, 6, Outline); Line(9, 23, 22, 9, 5, Steel);
            Line(10, 22, 21, 10, 3, Dark); Line(11, 21, 20, 11, 2, color);
            Box(22, 6, 5, 4, Light);
        }

        private static Color32 LightGold() => new Color32(255, 214, 112, 255);

        private void Disk(int cx, int cy, int radius, Color32 color)
        {
            for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
                if (x * x + y * y <= radius * radius) Box(cx + x, cy + y, 1, 1, color);
        }

        private void Line(int x, int y, int endX, int endY, int radius, Color32 color)
        {
            int steps = Mathf.Max(Mathf.Abs(endX - x), Mathf.Abs(endY - y));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)Mathf.Max(1, steps);
                Box(Mathf.RoundToInt(Mathf.Lerp(x, endX, t)) - radius,
                    Mathf.RoundToInt(Mathf.Lerp(y, endY, t)) - radius, radius * 2 + 1, radius * 2 + 1, color);
            }
        }

        private void Box(int x, int y, int width, int height, Color32 color)
        {
            for (int row = Mathf.Max(0, y); row < Mathf.Min(Size, y + height); row++)
            for (int col = Mathf.Max(0, x); col < Mathf.Min(Size, x + width); col++)
                pixels[col + (Size - 1 - row) * Size] = color;
        }

        public void Dispose()
        {
            foreach (var texture in textures.Values) Object.Destroy(texture);
            textures.Clear();
        }
    }
}
