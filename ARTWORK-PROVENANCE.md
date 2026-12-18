# Torchlight Relay artwork and release review

## Audio

All 25 WAV files in [the audio folder](Assets/Resources/Audio) are synthesized by [Tools/game_audio.py](Tools/game_audio.py). The source contains the notes, rhythms and instrument envelopes for *Hearthward*, its two accompaniment layers and the result themes. Oscillators, pitch sweeps and seeded filtered noise produce the ambience and gameplay effects. No external recordings, sample packs, soundfonts, MIDI files or existing song arrangements were used. An exhaustive melody similarity or legal clearance review has not been performed.

## Boss art

The first 30 sheets (Boss01–Boss10, including Vertical and Death) in `Assets/Resources/Bosses` are project-specific OpenAI image generations packed into transparent sprite sheets. No boss sheet was taken from a third-party boss pack. The original ten side-view sheets used the project's Tiny Swords warrior preview as a visual style reference. The vertical and defeat generations referenced those ten boss sheets. The project also uses code-drawn boss emblems. See [boss sheet hashes](BossArt.sha256) for the exact files covered by this review.

The [30 regional keyframe sheets](BossReview/Keyframes) are project-specific OpenAI image generations. The style reference was a contact sheet of the idle frames of Boss01–Boss10. Each prompt described the regional boss, equipment, coloring and directional poses. No outside game or franchise character was requested. The [atlas packer](Tools/boss_sprites.py) extracts the transparent poses, aligns them on a shared ground line, and sequences them with held poses, small motion offsets and a defeat fade. It produces Boss11–Boss40, their Vertical and Death companions, and Portraits.png. The review grid uses Pillow’s default font for labels outside the game. The names and artwork have not undergone legal clearance or an exhaustive similarity search.

The [OpenAI Terms of Use](https://openai.com/policies/terms-of-use/) address output ownership between the parties to the extent allowed by law and warn that outputs may be similar across users. Retain the applicable account agreement and generation records. Generation alone cannot establish exclusivity, copyright protection in every territory, or clearance of third-party rights.

## Source art

- The [Pixel Frog Tiny Swords listing](https://pixelfrog-assets.itch.io/tiny-swords) identifies the old download as “TS_old version_CC0 Licensed”. The local archive `Logs/pack.zip` contains Tiny Swords Update 010 and has SHA-256 `e4d79bd4514bad153cfa1cc8f4c8d8bf10ed39bf69bd98b83bdc46c03d14bb9c`. This matches the project README. All 191 local non-preview source PNGs in `Logs/ts` matched PNG contents in that archive by SHA-256. This is a local consistency check. No publisher-signed checksum was available.
- The editor atlas bakers read these sources to build TinySwords, Reinforcements and Interface. [CC0](https://creativecommons.org/publicdomain/zero/1.0/) allows commercial copying and modification. Do not assume the same license for other editions. Keep the source archive and a copy of the old-edition license listing in release records outside the disposable Logs directory.

## Outstanding store checks

1. The project uses Torchlight Relay for product and company. [Torchlight: Infinite](https://apps.apple.com/us/app/torchlight-infinite/id1593130084) is an existing game in the Torchlight franchise. The shared term warrants a trademark and confusion review for launch territories. No trademark clearance or decision about infringement has been made. Check the displayed developer name too.
2. Confirm the rights chain for launcher and splash art, promotional graphics, store screenshots, audio, fonts, packages and any assets added later. The source and boss checks above do not establish rights for the entire distribution. Keep permissions and source records for the final submitted build.
3. Review the final app, title, developer identity and listing under [Apple App Review Guidelines 4.1 and 5.2](https://developer.apple.com/app-store/review/guidelines/) and [Google Play intellectual property policy](https://support.google.com/googleplay/android-developer/answer/9888072?hl=en). Obtain a qualified review where clearance is uncertain. Neither store approval nor freedom from claims can be guaranteed.
