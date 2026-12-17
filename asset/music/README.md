# Infinite Store audio

The 65 source WAVs use 16-bit PCM at 44.1 kHz, except LightBankOff at 48 kHz. The [index](index.csv) lists durations, channel counts, loop settings, estimated intersample peaks and RMS levels. Only files ending in `_Loop` are designed to repeat.

| Folder | Files | Playback |
| --- | ---: | --- |
| Ambience | 13 | Play AfterHours in stereo. Place mono hums and flickers at lights. Trigger a distant cart or furniture drag occasionally. Play LightBankOff each time a bank of main lights shuts off during lights out. |
| Player | 21 | Choose from five steps per gait. Use the breathing loops and gasps for stamina changes. Fade out the heartbeat after danger passes. |
| Employee | 16 | Spatialize the patrol and chase steps, spoken lines, notice cue and grab. Time GrabRush before CatchImpact. |
| PA | 4 | Play one announcement at a time through a distant speaker. Each file includes its own chime and radio tail. |
| Music | 5 | Use ClosingTime at the title, the three synchronized layers during a run, and EndOfShift under the receipt. |
| UI | 6 | Play menu, pause and receipt sounds in 2D. Reserve NewBest for a record. |

## Mixing a run

Threat, Pursuit and Panic each contain eight bars at 120 BPM (16 seconds, 705,600 samples per channel). Start all three on the same audio clock, with Pursuit and Panic muted. Fade up Pursuit on detection and Panic at close range. Leave them running in sync as you fade back to Threat during search. Lower music under speech and the catch impact.

Use the existing footstep events for timing. Avoid playing the same take twice in a row. The crouch recordings already have a lower level, so audition them before applying additional attenuation. Keep AI detection distances independent of playback volume.

## Source notes

The music, ambience and effects were synthesized for this project. The four PA messages and three employee lines use original English text rendered with Microsoft Zira Desktop through Windows SAPI, then processed for the store. These are source assets only. The Unity game has separate import and playback settings.
