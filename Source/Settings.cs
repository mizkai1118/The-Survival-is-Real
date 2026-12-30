using Meitou.Modding;

namespace SurvivalNeeds;

// Shown in the game's settings. Rates are points (out of 100) per game hour.
public sealed class Settings
{
    [Setting("Thirst per hour", Min = 0, Max = 20, Step = 0.5)] public float Thirst { get; set; } = 4;
    [Setting("Water per drink", Min = 10, Max = 100, Step = 5)] public float PerDrink { get; set; } = 40;
    [Setting("Auto-drink below (0 = off)", Min = 0, Max = 90, Step = 5)] public float AutoDrink { get; set; } = 50;
    [Setting("Death from dehydration")] public bool ThirstKills { get; set; } = true;
    [Setting("Sprint seconds at athletics 1", Min = 1, Max = 60, Step = 1)] public float SprintSeconds { get; set; } = 2;
    [Setting("Jog seconds at athletics 1", Min = 2, Max = 120, Step = 1)] public float JogSeconds { get; set; } = 6;
    [Setting("Seconds to refill standing", Min = 2, Max = 120, Step = 1)] public float RestSeconds { get; set; } = 6;
    [Setting("Seconds to refill walking", Min = 2, Max = 120, Step = 1)] public float WalkSeconds { get; set; } = 10;
    [Setting("Run again at stamina (%)", Min = 10, Max = 100, Step = 5)] public float RunAgain { get; set; } = 50;
    [Setting("Swing cost multiplier", Min = 0, Max = 3, Step = 0.1)] public float SwingCost { get; set; } = 1;
    [Setting("Fatigue per hour awake", Min = 0, Max = 10, Step = 0.5)] public float Fatigue { get; set; } = 2;
    [Setting("Sleep recovery", Min = 4, Max = 40, Step = 1)] public float Sleep { get; set; } = 14;
    [Setting("Soreness")] public bool Soreness { get; set; } = true;
    [Setting("Soreness buildup", Min = 0, Max = 3, Step = 0.1)] public float SorenessRate { get; set; } = 1;
    [Setting("Skill gain when fresh", Min = 0.1, Max = 1, Step = 0.05)] public float GainFresh { get; set; } = 0.5f;
    [Setting("Skill gain when very sore", Min = 0, Max = 1, Step = 0.05)] public float GainSore { get; set; } = 0.1f;
    [Setting("Show stamina arc")] public bool Arc { get; set; } = true;
    [Setting("Arc size", Min = 0.5, Max = 2, Step = 0.1)] public float ArcSize { get; set; } = 1;
    [Setting("Arc left/right", Min = -100, Max = 100, Step = 5)] public float ArcX { get; set; } = 0;
    [Setting("Arc up/down (negative is up)", Min = -100, Max = 100, Step = 5)] public float ArcY { get; set; } = 0;
    [Setting("Show stat panel")] public bool Panel { get; set; } = true;
}
