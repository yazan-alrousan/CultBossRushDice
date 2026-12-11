/// <summary>Which kind of roll is happening. Augments check this.</summary>
public enum RollType
{
    Initiative,
    Attack,
    Defense,
    Damage,
    Mitigation,  //only available when withstand is equipped
}

/// <summary>
/// Things that can receive a flat bonus. Bonuses come ONLY from
/// augments, weapons and monster data, never from base player stats.
/// </summary>
public enum BonusType
{
    MaxHP,
    Initiative,
    Attack,
    Defense,   // for the player: added to the defense roll. For enemies: added to their fixed defense.
    Damage
}
