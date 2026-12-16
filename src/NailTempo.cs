namespace Wayfinder {
public sealed partial class Survey {
    NailTempo tempo;
    void SyncTempo(){
        var h=tempoEnabled&&gm?gm.hero_ctrl:null;
        if(tempo!=null&&ReferenceEquals(tempo.hero,h))return;
        tempo?.Restore();
        tempo=h?new NailTempo(h):null;
    }
}

// DoAttack chooses a cooldown and Attack chooses a duration per swing.
// Quick Slash has a longer duration than cooldown. Keep their native ratio,
// including both charm states, without clearing either in-flight timer.
internal sealed class NailTempo {
    internal readonly HeroController hero;
    internal const float Factor=.85f;
    readonly float cooldown,quickCooldown,duration,quickDuration;
    internal NailTempo(HeroController h){
        hero=h;
        cooldown=h.ATTACK_COOLDOWN_TIME;
        quickCooldown=h.ATTACK_COOLDOWN_TIME_CH;
        duration=h.ATTACK_DURATION;
        quickDuration=h.ATTACK_DURATION_CH;
        h.ATTACK_COOLDOWN_TIME=cooldown*Factor;
        h.ATTACK_COOLDOWN_TIME_CH=quickCooldown*Factor;
        h.ATTACK_DURATION=duration*Factor;
        h.ATTACK_DURATION_CH=quickDuration*Factor;
    }
    static void Undo(ref float value,float original){
        if(value.Equals(original*Factor))value=original;
    }
    internal void Restore(){
        if(!hero)return;
        Undo(ref hero.ATTACK_COOLDOWN_TIME,cooldown);
        Undo(ref hero.ATTACK_COOLDOWN_TIME_CH,quickCooldown);
        Undo(ref hero.ATTACK_DURATION,duration);
        Undo(ref hero.ATTACK_DURATION_CH,quickDuration);
    }
}
}
