"""Sound effect recipes. Each function returns a rendered Track."""

from synth import Track, note_freq, saw, square, triangle


def pulse(duty):
    return lambda p: square(p, duty)


def shoot():
    """The player's revolver: a short bright crack. Plays many times a second, so it stays quiet."""
    t = Track(0.12)
    t.add_noise(0, 0.05, 0.35, smoothing=0.05, decay_power=2.5, seed=1)
    t.add_tone(0, 0.04, 1500, pulse(0.25), 0.12, freq_end=500, release=0.02)
    return t


def enemy_shoot():
    """A wet spit of cursed bile."""
    t = Track(0.25)
    t.add_tone(0, 0.14, 520, pulse(0.125), 0.16, freq_end=180, release=0.04, vibrato=0.03)
    t.add_noise(0, 0.1, 0.18, smoothing=0.6, decay_power=1.5, seed=2)
    return t


def hit():
    """A bullet thumps into rotten flesh."""
    t = Track(0.12)
    t.add_noise(0, 0.06, 0.4, smoothing=0.7, decay_power=2.0, seed=3)
    t.add_tone(0, 0.05, 220, triangle, 0.35, freq_end=110, release=0.02)
    return t


def enemy_die():
    """A zombie collapses: a squelch into a falling groan."""
    t = Track(0.45)
    t.add_noise(0, 0.18, 0.55, smoothing=0.8, decay_power=1.6, seed=4)
    t.add_tone(0, 0.3, 180, saw, 0.16, freq_end=60, release=0.1, vibrato=0.04)
    t.add_tone(0, 0.12, 120, triangle, 0.45, freq_end=50, release=0.05)
    return t


def burst():
    """A bloater pops: a heavy wet boom."""
    t = Track(0.8)
    t.add_noise(0, 0.5, 0.7, smoothing=0.88, decay_power=1.4, seed=5)
    t.add_tone(0, 0.35, 110, triangle, 0.7, freq_end=35, release=0.1)
    t.add_tone(0.02, 0.2, 400, pulse(0.5), 0.1, freq_end=120, release=0.05)
    return t


def player_hurt():
    """The player takes a hit: a harsh descending buzz."""
    t = Track(0.4)
    t.add_tone(0, 0.25, 440, pulse(0.5), 0.22, freq_end=110, release=0.06)
    t.add_noise(0, 0.15, 0.35, smoothing=0.3, decay_power=1.5, seed=6)
    return t


def dash():
    """A quick whoosh."""
    t = Track(0.3)
    t.add_noise(0, 0.22, 0.4, smoothing=0.55, decay_power=0.8, seed=7)
    t.add_tone(0, 0.18, 300, triangle, 0.12, freq_end=900, release=0.05)
    return t


def coin():
    """A soul coin is collected: two high chimes."""
    t = Track(0.25)
    t.add_tone(0, 0.05, note_freq("B5"), pulse(0.25), 0.16, release=0.03)
    t.add_tone(0.05, 0.12, note_freq("E6"), pulse(0.25), 0.16, release=0.08)
    return t


def heal():
    """A heart is picked up: a warm rising triad."""
    t = Track(0.6)
    for i, name in enumerate(["C5", "E5", "G5", "C6"]):
        t.add_tone(i * 0.06, 0.2, note_freq(name), triangle, 0.3, release=0.15)
    return t


def wave_start():
    """A tolling bell before each wave."""
    t = Track(1.6)
    for freq, volume in [(note_freq("E3"), 0.4), (note_freq("E4"), 0.2), (note_freq("B4") * 1.01, 0.1)]:
        t.add_tone(0, 0.05, freq, triangle, volume, attack=0.002, decay=0.1, sustain=0.5, release=1.4)
    return t


def wave_clear():
    """The wave is cleared: a bright fanfare."""
    t = Track(1.2)
    for name, at, length in [("E5", 0.0, 0.1), ("G5", 0.11, 0.1), ("B5", 0.22, 0.1), ("E6", 0.33, 0.55)]:
        t.add_tone(at, length, note_freq(name), pulse(0.25), 0.22, release=0.15)
    t.add_tone(0.33, 0.55, note_freq("E3"), triangle, 0.4, release=0.25)
    return t


def upgrade():
    """An upgrade is chosen: a sparkling arpeggio."""
    t = Track(0.9)
    for i, name in enumerate(["E5", "G#5", "B5", "E6", "G#6"]):
        t.add_tone(i * 0.06, 0.1 if i < 4 else 0.4, note_freq(name), pulse(0.125), 0.18,
                   release=0.1, vibrato=0.006 if i == 4 else 0.0)
    return t


def boss_roar():
    """The Lich rises: a low growl under a dissonant swell."""
    t = Track(2.0)
    t.add_tone(0, 1.5, 55, saw, 0.3, freq_end=48, attack=0.2, release=0.4, vibrato=0.02)
    t.add_tone(0, 1.5, 58.3, saw, 0.25, freq_end=50, attack=0.2, release=0.4, vibrato=0.02)
    t.add_tone(0.2, 1.2, note_freq("A#4"), pulse(0.125), 0.08, attack=0.5, release=0.3, vibrato=0.01)
    t.add_noise(0, 1.6, 0.25, smoothing=0.92, decay_power=0.7, seed=8)
    return t


def game_over():
    t = Track(2.2)
    for name, at, length in [("E4", 0.0, 0.3), ("D4", 0.35, 0.3), ("C4", 0.7, 0.3), ("B3", 1.05, 0.9)]:
        t.add_tone(at, length, note_freq(name), triangle, 0.35, release=0.2, vibrato=0.006)
    t.add_tone(1.05, 0.9, note_freq("E2"), triangle, 0.4, release=0.3)
    return t


def click():
    t = Track(0.08)
    t.add_tone(0, 0.025, 1300, pulse(0.5), 0.2, freq_end=900, release=0.02)
    return t


def denied():
    """A short low buzz for an action that is not allowed."""
    t = Track(0.2)
    t.add_tone(0, 0.12, 140, pulse(0.5), 0.15, release=0.04)
    return t


EFFECTS = {
    "shoot.ogg": shoot,
    "enemy_shoot.ogg": enemy_shoot,
    "hit.ogg": hit,
    "enemy_die.ogg": enemy_die,
    "burst.ogg": burst,
    "player_hurt.ogg": player_hurt,
    "dash.ogg": dash,
    "coin.ogg": coin,
    "heal.ogg": heal,
    "wave_start.ogg": wave_start,
    "wave_clear.ogg": wave_clear,
    "upgrade.ogg": upgrade,
    "boss_roar.ogg": boss_roar,
    "game_over.ogg": game_over,
    "click.ogg": click,
    "denied.ogg": denied,
}
