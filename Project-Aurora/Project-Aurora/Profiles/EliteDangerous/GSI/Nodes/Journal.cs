using System;
using AuroraRgb.Nodes;
using AuroraRgb.Profiles.EliteDangerous.GSI.Nodes.Journal;
using AuroraRgb.Profiles.EliteDangerous.GSI.Nodes.Journal.Events;
using AuroraRgb.Utils;
using Raiqub.Generators.EnumUtilities;

namespace AuroraRgb.Profiles.EliteDangerous.GSI.Nodes;

[EnumGenerator]
public enum StarClass
{
    None,
    O, B, A, F, G, K, M, L, T, Y, //Main sequence
    TTS, AeBe, //Proto stars
    W, WN, WNC, WC, WO, //Wolf-Rayet
    CS, C, CN, CJ, CH, CHd, //Carbon stars
    MS, S,
    D, DA, DAB, DAO, DAZ, DAV, DB, DBZ, DBV, DO, DOV, DQ, DC, DCV, DX, //White dwarfs
    N, //Neutron
    H, //Black Hole
    X, //exotic
    SupermassiveBlackHole,
    A_BlueWhiteSuperGiant,
    F_WhiteSuperGiant,
    M_RedSuperGiant,
    M_RedGiant,
    K_OrangeGiant,
    RoguePlanet,
    Nebula,
    StellarRemnantNebula,
}
public enum FighterStatus
{
    None, Launched, Unmanned
}

public enum FSDState
{
    Idle, CountdownSupercruise, CountdownHyperspace, InHyperspace
}

public class SimpleShipLoadout
{
    public bool hasChaff;
    public bool hasHeatSink;
    public bool hasShieldCellBank;
}
    
public class JournalFile : Node
{
    public FighterStatus fighterStatus = FighterStatus.None;
        
    public SimpleShipLoadout shipLoadout = new SimpleShipLoadout();
    public SimpleShipLoadout fighterLoadout = new SimpleShipLoadout();

    public bool initialJournalRead = true;
        
    public FSDState fsdState;
    private long fsdChargeStartTime = -1;
    public StarClass jumpStarClass = StarClass.None;
        
    private bool nextLoadoutIsFighter = false;

    public bool fsdWaitingCooldown = false;
    public bool fsdWaitingSupercruise = false;

    public StarClass ExitStarClass = StarClass.None;
        
    private void SetModulesFromLoadout(Loadout loadout)
    {
        if (loadout.Modules is not { } modules)
        {
            nextLoadoutIsFighter = false;
            return;
        }

        SimpleShipLoadout loadoutToChange = nextLoadoutIsFighter ? fighterLoadout : shipLoadout;
            
        bool hasChaff = false;
        bool hasHeatSink = false;
        bool hasShieldCellBank = false;

        foreach (var module in modules) {
            if (module?.Item is not { } item) continue;
            if(item.StartsWith("hpt_chafflauncher_")) {
                hasChaff = true;
            } else if(item.StartsWith("hpt_heatsinklauncher_")) {
                hasHeatSink = true;
            } else if(item.StartsWith("int_shieldcellbank_")) {
                hasShieldCellBank = true;
            }
        }
            
        loadoutToChange.hasChaff = hasChaff;
        loadoutToChange.hasHeatSink = hasHeatSink;
        loadoutToChange.hasShieldCellBank = hasShieldCellBank;

        nextLoadoutIsFighter = false;
    }

    private void ResetFsd()
    {
        fsdState = FSDState.Idle;
        fsdChargeStartTime = -1;
    }

    private void SetFsdWaitingCooldown(bool fsdWaitingCooldown)
    {
        this.fsdWaitingCooldown = fsdWaitingCooldown && !initialJournalRead;
    }
    private void SetFsdWaitingSupercruise(bool fsdWaitingSupercruise)
    {
        this.fsdWaitingSupercruise = fsdWaitingSupercruise && !initialJournalRead;
    }

    public void ProcessEventForFSD(JournalEvent journalEvent)
    {
        switch(journalEvent.@event) {
            case EventType.StartJump:
                StartJump startJump = (StartJump) journalEvent;
                if(startJump.JumpType == JumpType.Hyperspace)
                {
                    fsdState = FSDState.CountdownHyperspace;
                    jumpStarClass = EnumUtils.ParseGenerated<StarClass>(startJump.StarClass, StarClassFactory.TryParse, ignoreCase: true) ?? StarClass.K;
                } else {
                    fsdState = FSDState.CountdownSupercruise;
                    jumpStarClass = StarClass.None;
                    SetFsdWaitingSupercruise(true);
                }

                SetFsdWaitingCooldown(true);
                fsdChargeStartTime = Time.GetMillisecondsSinceEpoch();
                break;
            case EventType.SupercruiseEntry:
                ResetFsd();
                SetFsdWaitingCooldown(false);
                break;
            case EventType.SupercruiseExit:
                ResetFsd();
                SetFsdWaitingCooldown(true);
                break;
            case EventType.FSDJump:
                ResetFsd();
                SetFsdWaitingCooldown(true);
                ExitStarClass = jumpStarClass;
                break;
            case EventType.Music:
                if (fsdState == FSDState.CountdownHyperspace && ((Music)journalEvent).MusicTrack == "NoTrack")
                {
                    ResetFsd();
                    fsdState = FSDState.InHyperspace;
                }
                break;
        }
    }

    public void ProcessEvent(JournalEvent journalEvent)
    {
        switch (journalEvent.@event) {
            case EventType.LaunchFighter:
                fighterStatus = FighterStatus.Launched;
                nextLoadoutIsFighter = true;
                break;
            case EventType.FighterDestroyed:
            case EventType.DockFighter:
                fighterStatus = FighterStatus.None;
                break;
            case EventType.Loadout:
                SetModulesFromLoadout((Loadout) journalEvent);
                break;
        }
            
        ProcessEventForFSD(journalEvent);
    }
}