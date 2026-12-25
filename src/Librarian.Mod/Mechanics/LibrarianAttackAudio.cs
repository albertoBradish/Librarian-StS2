using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.TestSupport;

namespace Librarian.Mechanics;

internal static class LibrarianAttackAudio
{
    private const string Fire = "event:/sfx/characters/attack_fire";
    private const string Burst = "event:/sfx/enemy/enemy_attacks/living_fog/living_fog_explode";
    private const string Wave = "event:/sfx/enemy/enemy_attacks/soul_fysh/soul_fysh_wave";

    // The game's SFX buses control these, independently of optional orb feedback.
    internal static void Contact(CardModel card)
    {
        if (TestMode.IsOn || card.Owner.Creature.IsDead) return;
        switch (card.GetType().Name)
        {
            case "SeedburialStrike" or "EarthCollapse" or "AshenBlow":
                NDebugAudioManager.Instance?.Play("heavy_attack.mp3");
                break;
            case "BookBurning" or "FlameBurst" or "OverloadBurn":
                SfxCmd.Play(Fire, .72f);
                SfxCmd.Play(Burst, .48f);
                break;
            case "FlameStrike" or "ScatteredFlames" or "FireInscription" or "BurnRoots" or "EmberReckoning":
                SfxCmd.Play(Fire, .75f);
                break;
            case "SteamBlast":
                SfxCmd.Play(Burst, .7f);
                break;
            case "SeaBurial" or "TidalErosion" or "TidalStrike" or "WaveStrike" or "SeverCurrent":
                SfxCmd.Play(Wave, .62f);
                break;
            case "NeedleFlurry" or "GapNeedle" or "FlyingPages":
                NDebugAudioManager.Instance?.Play("dagger_throw.mp3", .6f);
                break;
            case "TreeRingBurst" or "Rootbind":
                NDebugAudioManager.Instance?.Play("blunt_attack.mp3", .85f);
                break;
        }
    }
}
