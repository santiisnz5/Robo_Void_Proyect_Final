using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RobotSurvivor.Prototype;
internal static class InventoryHarness
{
    private static int checks;
    private static void Assert(bool b, string name) { checks++; if (!b) throw new Exception(name); }
    private static void Main()
    {
        var config = (PrototypeSettings)RuntimeHelpers.GetUninitializedObject(typeof(PrototypeSettings));
        config.playerHealth=100;config.moveSpeed=6;config.maxProjectilesPerAttack=32;
        var catalog=(GameCatalog)RuntimeHelpers.GetUninitializedObject(typeof(GameCatalog));
        catalog.weapons=ArsenalCatalog.Create();catalog.strengths=new StrengthDefinition[7];catalog.items=new ItemDefinition[12];catalog.rarityWeights=new float[]{60,28,10,2};
        float[] values={20,.15f,15,.07f,.12f,1,.01f};
        for(int i=0;i<7;i++)catalog.strengths[i]=new StrengthDefinition{id=(StrengthId)i,title="S"+i,description="strength",value=values[i]};
        for(int i=0;i<12;i++)catalog.items[i]=new ItemDefinition{title="I"+i,rarity=(ItemRarity)(i/3),effect=i==0?ItemEffect.Health:ItemEffect.Damage,value=i==0?15:.1f};
        Assert(catalog.ValidateCatalog()==null,"catalog validation");
        var s=new RunStats(config,catalog);Assert(s.WeaponCount==1&&s.StrengthCount==0&&s.MaxHealth==100,"initial inventory");
        for(int i=0;i<4;i++)Assert(s.Apply(new UpgradeChoice(UpgradeCategory.Strength,i)),"acquire strength");
        Assert(s.StrengthCount==4&&!s.Apply(new UpgradeChoice(UpgradeCategory.Strength,4)),"fifth strength rejected");
        Assert(s.Apply(new UpgradeChoice(UpgradeCategory.Strength,0))&&s.StrengthCount==4,"repeat has no slot cost");
        float before=s.MaxHealth;s.AddItem(0);s.AddItem(0);Assert(s.ItemCount(0)==2&&s.MaxHealth==before+30&&s.StrengthCount==4,"items stack outside slots");
        for(int i=0;i<4;i++)while(s.CanUpgradeWeapon((WeaponId)i))Assert(s.Apply(new UpgradeChoice(UpgradeCategory.Weapon,i)),"weapon rank");
        for(int i=0;i<4;i++)for(int rank=0;rank<20;rank++)Assert(s.Apply(new UpgradeChoice(UpgradeCategory.Strength,i)),"strength rank");
        var choices=new List<UpgradeChoice>();s.Candidates(choices);Assert(choices.Count==4,"equipped strengths offered");foreach(var c in choices)Assert(c.Category==UpgradeCategory.Strength&&s.StrengthLevel((StrengthId)c.Index)>0,"no invalid offers");
        before=s.MaxHealth;float damage=s.Damage;s.AddObjectiveHealth(20);s.AddObjectiveDamage(.1f);Assert(s.MaxHealth==before+20&&s.Damage>damage&&s.StrengthCount==4,"objective bonus outside slots");
        var clean=new RunStats(config,catalog);Assert(clean.MaxHealth==100&&clean.WeaponCount==1&&clean.StrengthCount==0&&clean.ItemCount(0)==0&&clean.ObjectiveDamage==0,"fresh attempt reset");
        for(int i=0;i<500;i++)clean.AddItem(1);for(int i=0;i<4;i++)Assert(clean.WeaponProjectiles((WeaponId)i)<=32&&clean.WeaponCooldown((WeaponId)i)>=.08f,"budgets");
        Console.WriteLine("PASS inventory, stacking, slot limits, rank limits, objective rewards, reset and budgets: "+checks+" assertions with the actual Unity Mathf/Color assemblies. No native scene APIs were executed.");
    }
}
