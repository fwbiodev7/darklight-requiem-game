# Forge — continuity after ad05dfd6
Branch chatgpt/forge-visual-dna-next; no Unity/main edits. 
## Findings
Previous API hardcoded Loki East, omitted actual character/direction, ignored planned model; previous loop accepted any successful inference; cache omitted canonical reference and model; prior UI requested the wrong payload and response fields. Moto was still in profile, Loki classification contradicted creator. Generated DNA frames directory absent from GitHub. 
## Changes
Canonical direction required. Fabius Normal and Lucius Normal extracted read-only using source metadata and hash; Fabius rects bottom-left, Lucius idle top-left. Exact atlas bounds required. Ultimate Loki only East currently present in references: missing other directions intentionally blocked. Other forms need verified source manifests, not fallback to Normal. Set DARKLIGHT_RESOURCES_ROOT to local Resources/Darklight folder, DARKLIGHT_LOCAL_SD_ROOT to existing model installation. 
Precision-only canonical animation, 8 individual candidates, bounded retry with color/silhouette identity proxy; unresolved slots prohibit final sheet. Uniform scale estimated from first candidate, not anatomically verified. Raw images preserved. VFX independent. No cross-job cache. No approval inferred from histogram, no verified VLM, no trained LoRA. Original legacy Turbo remains in other modules and must not be used for canonical assets.
## Codex CLI
Start server.py in isolated checkout, ensure no concurrent GPU jobs, then from ArtStudio/sprite_studio:
python forge_cli.py plan --action RajadaArcana --direction E
python forge_cli.py generate --action RajadaArcana --direction E --description "Preserve canonical body, open palm, no embedded VFX"
The plan command performs no GPU inference. The generate command returns JSON with candidate paths, identity proxies and unresolved frames. Candidate assets require visual review and correct runtime events before integration. 100ms GIF is preview only. Never integrate automatically. 
## Pending
Verify actual atlas extraction on Windows, especially metadata consistency and all Ultimate Loki directions. Integrate verified explicit identity/pose/equipment image sources beyond identity; do not claim four separate neural conditioning channels. Add real motion landmarks, multi-seed calibration of identity proxy, genuine selective retry across sessions, separate VFX export, native resolution quality benchmark, VLM and exclusive LoRA if feasible. Preserve 8GiB free. Existing tests for old Turbo and skin classification need updating; new regression tests in test_dna_next.py. 
