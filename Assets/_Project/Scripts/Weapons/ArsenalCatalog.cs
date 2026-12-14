using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public static class ArsenalCatalog
    {
        public static Color32 Color(WeaponId id)
        {
            uint rgb;
            switch (id)
            {
                case WeaponId.NutGun: rgb = 0xFFD166; break;
                case WeaponId.OrbitalSaw: rgb = 0x00BBF9; break;
                case WeaponId.ElectricCoil: rgb = 0x72EFDD; break;
                case WeaponId.HomingMissiles: rgb = 0xFF5400; break;
                case WeaponId.RicochetDisc: rgb = 0xFF007F; break;
                case WeaponId.PneumaticNailer: rgb = 0xFFBE0B; break;
                case WeaponId.AcidMortar: rgb = 0x38B000; break;
                case WeaponId.GravityPulse: rgb = 0x8338EC; break;
                case WeaponId.IndustrialLaser: rgb = 0xFF1654; break;
                case WeaponId.PlasmaRadiator: rgb = 0xFB5607; break;
                case WeaponId.MicroDroneBay: rgb = 0x3A86FF; break;
                case WeaponId.MagneticMineLayer: rgb = 0xFF0055; break;
                case WeaponId.WindNeedler: rgb = 0xFFD46A; break;
                case WeaponId.InductionNet: rgb = 0x45F5DB; break;
                case WeaponId.SlagCannon: rgb = 0xFF7624; break;
                case WeaponId.CobaltStinger: rgb = 0x529BFF; break;
                default: rgb = 0x9AFF35; break;
            }
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        public static WeaponDefinition[] Create()
        {
            return new[]
            {
                Make(WeaponId.NutGun,"Lanzatuercas",14,.7f,22,1,"Tuercas rápidas que se destruyen al chocar con cobertura.","Más tuercas hacia objetivos distintos.","Reduce el intervalo entre ráfagas."),
                Make(WeaponId.OrbitalSaw,"Sierra Orbital",8,.45f,2.4f,1,"Sierras equidistantes que dañan por contacto con línea despejada.","Añade hojas equidistantes en la órbita.","Acelera el giro y los ticks de contacto."),
                Make(WeaponId.ElectricCoil,"Bobina Eléctrica",10,1.5f,12,1,"Rayos con saltos de hasta 6 m; cada salto comprueba LOS.","Más rayos iniciales y más saltos por rayo.","Reduce el intervalo entre descargas."),
                Make(WeaponId.HomingMissiles,"Lanzamisiles",28,2.2f,24,1,"Misiles guiados; explotan contra enemigos o paredes en 3.5 m.","Más misiles hacia objetivos distintos.","Reduce el intervalo de lanzamiento."),
                Make(WeaponId.RicochetDisc,"Discos de Rebote",17,1.1f,22,1,"Discos magnéticos: tres rebotes base contra paredes y enemigos; el nivel aumenta velocidad y rebotes.","Más discos simultáneos.","Reduce el intervalo entre discos."),
                Make(WeaponId.PneumaticNailer,"Clavadora Neumática",24,1.6f,26,1,"Barras de acero que atraviesan todos los enemigos; las paredes las detienen.","Más barras repartidas entre enemigos.","Reduce el intervalo de disparo."),
                Make(WeaponId.AcidMortar,"Mortero de Ácido",5,3.2f,18,1,"Botes parabólicos; charcos durante 5 s, daño periódico y ralentización del 30%.","Más botes y zonas de ácido.","Más lanzamientos y ticks de ácido más frecuentes."),
                Make(WeaponId.GravityPulse,"Pulso Gravitacional",20,2.6f,8,1,"Conos que apuntan a la mayor densidad visible y empujan físicamente a los enemigos.","Más conos distintos hasta cubrir 360°.","Reduce el intervalo entre pulsos."),
                Make(WeaponId.IndustrialLaser,"Láser Industrial",6,3.5f,20,1,"Corte continuo de 1.5 s; reasigna al instante un blanco muerto o bloqueado.","Más haces independientes hacia blancos distintos.","Acelera los ticks de corte y reduce la espera."),
                Make(WeaponId.PlasmaRadiator,"Radiador de Plasma",4,.25f,6,1,"Conos de plasma cúbico; ignoran el 50% de armadura y se detienen ante paredes.","Más boquillas orientadas a distintas direcciones.","Acelera los ticks del plasma."),
                Make(WeaponId.MicroDroneBay,"Bahía de Micro-Drones",5,8,22,1,"Drones que orbitan, persiguen disparando ráfagas y explotan al agotar la batería.","Más drones por despliegue.","Reconstrucción y ráfagas de drones más rápidas."),
                Make(WeaponId.MagneticMineLayer,"Minas Magnéticas",34,3.5f,14,1,"Minas que aterrizan, detectan, saltan, se adhieren y detonan tras 0.4 s.","Más minas desplegadas en abanico.","Reduce el intervalo de despliegue."),
                Make(WeaponId.WindNeedler,"Agujas de Viento",7,.64f,17,2,
                    "Dispara dos agujas rápidas. El parpadeo de Aero-X recarga el arma.",
                    "Añade agujas repartidas entre los enemigos visibles.","Reduce el intervalo entre ráfagas."),
                Make(WeaponId.InductionNet,"Red de Inducción",9,1.15f,14,1,
                    "Descarga electricidad alrededor del objetivo y ralentiza un 40% a los enemigos alcanzados.",
                    "Añade descargas dirigidas a más objetivos visibles.","Reduce el intervalo entre descargas."),
                Make(WeaponId.SlagCannon,"Cañón de Escoria",14,.95f,9,1,
                    "Dispara escoria a corta distancia. Estalla al chocar y daña a los enemigos cercanos.",
                    "Lanza más cargas explosivas.","Reduce el intervalo de disparo."),
                Make(WeaponId.CobaltStinger,"Aguijón Cobalto",18,.93f,26,1,
                    "Rayo de precisión instantáneo que ignora el 35% de la armadura del objetivo.",
                    "Añade rayos simultáneos hacia los objetivos visibles.","Reduce la espera entre disparos."),
                Make(WeaponId.IsotopeEmitter,"Emisor Isotópico",13,1.25f,6,1,
                    "Emite un pulso alrededor del chasis. Daña y empuja a hasta tres enemigos visibles.",
                    "Cada proyectil adicional permite alcanzar a tres enemigos más.","Reduce el intervalo entre pulsos.")
            };
        }

        private static WeaponDefinition Make(WeaponId id, string title, float damage, float cooldown, float range, int count,
            string description, string projectiles, string rate)
        {
            var result = new WeaponDefinition { id = id, title = title, damage = damage, cooldown = cooldown, range = range,
                maxLevel = 8, projectiles = count, growth = .2f, rangeGrowth = id == WeaponId.OrbitalSaw ? .2f : .4f,
                description = description, projectileSynergy = projectiles, attackRateSynergy = rate };
            if (id == WeaponId.PneumaticNailer) result.projectileSpeed = 52;
            if (id == WeaponId.RicochetDisc) { result.projectileSpeed = 23; result.lifetime = 6; }
            if (id == WeaponId.AcidMortar) { result.duration = 5; result.areaRadius = 3; result.tickInterval = .4f; }
            if (id == WeaponId.MicroDroneBay) { result.duration = 5; result.tickInterval = .55f; result.areaRadius = 2.5f; }
            if (id == WeaponId.MagneticMineLayer) { result.duration = 10; result.areaRadius = 3.5f; }
            if (id == WeaponId.WindNeedler) { result.projectileSpeed = 38; result.lifetime = 1.2f; }
            if (id == WeaponId.InductionNet) { result.areaRadius = 2.6f; result.slow = .4f; result.duration = 1.65f; }
            if (id == WeaponId.SlagCannon) { result.areaRadius = 2.7f; result.projectileSpeed = 19; result.lifetime = 1.1f; }
            if (id == WeaponId.CobaltStinger) result.armorPenetration = .35f;
            if (id == WeaponId.IsotopeEmitter) { result.areaRadius = range; result.knockback = 5; result.rangeGrowth = .25f; }
            return result;
        }
    }
}
