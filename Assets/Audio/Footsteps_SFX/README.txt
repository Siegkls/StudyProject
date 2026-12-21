Footsteps SFX - FREE SAMPLE v1.0
============================================================

36 footstep sounds picked from the full Footsteps SFX pack (324 sounds), same quality and formats:
one walk, one run and one jump landing on each of the 12 surfaces, plus the Godot pool script and demo scene.
Full pack (324 sounds, $6.99): https://reebo0.itch.io/footsteps-sfx

FORMATS
  WAV  44.1 kHz, 16-bit, stereo   (WAV/<surface>/<name>.wav)
  OGG  Vorbis q6, 44.1 kHz, stereo, same names (OGG/<surface>/<name>.ogg)
  Every file: one footstep (a walk step is heel + ball of the foot), trimmed so the step starts at once,
  DC-free, short fade in/out (no clicks), true peak at or below -1 dBFS, loudness matched per sound type
  and the same on every surface, so the level does not jump when the floor changes
  (catalog.csv lists duration, loudness and peak of each file).
  Stone has a dungeon / hall reverb tail and metal rings out; longest file 1.32 s.

FILE NAMES
  <surface>_<type>_<NN>   e.g. grass_walk_01.wav, wood_run_01.ogg, gravel_land_01.wav
  types in this sample: walk, run, land (jump landing, both feet)
  NN = variation number. Pick a random variation for every step.

CONTENTS (sound types and variations per surface)
  concrete    3   Concrete
                walk x1, run x1, land x1
  stone       3   Stone (dungeon)
                walk x1, run x1, land x1
  wood        3   Wood
                walk x1, run x1, land x1
  metal       3   Metal
                walk x1, run x1, land x1
  grass       3   Grass
                walk x1, run x1, land x1
  leaves      3   Dry leaves
                walk x1, run x1, land x1
  gravel      3   Gravel
                walk x1, run x1, land x1
  dirt        3   Dirt
                walk x1, run x1, land x1
  sand        3   Sand
                walk x1, run x1, land x1
  snow        3   Snow
                walk x1, run x1, land x1
  mud         3   Mud
                walk x1, run x1, land x1
  water       3   Shallow water
                walk x1, run x1, land x1

HOW TO USE
  Godot 4.4+: copy the whole Footsteps_SFX folder into your project root (res://Footsteps_SFX/).
    - Godot/demo/footsteps_demo.tscn: a button per sound type, and a floor made of every surface:
      hold Left/Right to walk, Shift to run, Space to jump. Open it and press F6.
    - Godot/sfx_pool.gd: a small player pool. Add it as an Autoload named Sfx, then:
        Sfx.play("res://Footsteps_SFX/OGG/grass/grass_walk_01.ogg")
        Sfx.play_variation("res://Footsteps_SFX/OGG/grass", "grass_walk")    # random variation, no repeats
        Sfx.play_2d("res://Footsteps_SFX/OGG/wood/wood_run_01.ogg", global_position)
      Each play gets a small random pitch/volume offset so a long walk does not sound mechanical.
    - In your character: while moving on the ground, play one step every ~0.45 s (walk) or ~0.3 s (run)
      on the surface under the feet (read it from the floor tile, physics material or a group name).
  Unity:     drag the WAV or OGG files into Assets/ and play them from an AudioSource (PlayOneShot per step).
  GameMaker: add a Sound asset per file and use audio_play_sound(snd, 0, false).
  Other:     any engine or tool that reads WAV or OGG (Unreal, Defold, Construct, RPG Maker, FMOD, Wwise...).

LICENSE
  Royalty-free for commercial and non-commercial games and apps. Credit appreciated, not required.
  Do not resell or redistribute the sounds as-is (alone or in an asset pack). See LICENSE.txt.

LINKS
  Full pack (324 sounds): https://reebo0.itch.io/footsteps-sfx
  Listen to every sound of the full pack in your browser: https://reebo0.itch.io/footsteps-sfx-free-sample

REEBOO Labs - reebo0.itch.io - Alrabia@reeboolabs.com
