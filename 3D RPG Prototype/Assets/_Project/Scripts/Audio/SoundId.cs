namespace _3DRPGPrototype
{
    /// <summary>
    /// Every sound of the game. The files are found by the name: AxeHit = Axe_Hit_1.wav, Axe_Hit_2.wav...
    /// New sounds are added only at the END, because the bank remembers the numbers.
    /// </summary>
    public enum SoundId
    {
        None,

        // interface
        Click, WindowOpen, WindowClose, Item, Coins, Success, Warning, TaskDone,

        // work
        Footstep, AxeHit, TreeFall, PickHit, HammerHit, AnvilHit, Swing, PickUp, PutDown, Eat, Talk, Break,

        // events
        MorningBell, NightHorn, RaidHorn, Battle, Victory, Defeat, CaravanBells,

        // surroundings
        Wind, Birds, Crickets, River, Waterfall, Fire, Forge, Saw, Crowd, Sheep,

        // music
        MusicMorning, MusicDay, MusicNight
    }

    public enum SoundChannel { Music, Effects, Ambience }
}
