MAX BIPEDAL SPRITES — ASSET REPLACEMENT GUIDE
=============================================

The 3 bipedal sprites:
- Max_StandIdle.png (standing upright on 2 legs)
- Max_WalkBipedal1.png (2-legged walk stride 1)
- Max_WalkBipedal2.png (2-legged walk stride 2)

were composited using Max's real head, ringed tail, and exact tabby palette from Max_Idle.png
as clean functional sprites while the AI image generator was temporarily rate-limited.

To swap in custom hand-drawn or newly generated bipedal art later:
1. Replace those 3 PNG files (224x192, transparent background, right-facing, bottom-aligned)
   with the exact same filenames in Assets/Sprites/Player/.
2. No code or prefab rewiring is required — Unity automatically updates Max's 2-legged idle/walk!
