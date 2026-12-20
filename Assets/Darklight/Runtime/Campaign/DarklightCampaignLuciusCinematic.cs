using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        GameObject luciusDialogueStage;
        Vector2 luciusDialogueAnchor;
        bool luciusDialogueStaged;
        Light2D reunionLight;
        bool reunionBeforeDuel;

        internal bool LuciusCinematicAudioActive => luciusDialogueStaged && luciusDialogueStage != null && panel == "Dialogue" &&
            !PhaseLoading && !Training && health != null && !health.IsDead;

        void SpeakLuciusCinematic(string[] lines, Vector2 luciusFoot, bool beforeDuel, Action next)
        {
            ClearLuciusCinematic();
            reunionBeforeDuel=beforeDuel;
            luciusDialogueAnchor = luciusFoot;
            luciusDialogueStage = new GameObject("Cena de Lucius");
            luciusDialogueStage.transform.SetParent(levelRoot, false);
            luciusDialogueStage.transform.position = luciusFoot;
            luciusDialogueStaged = true;
            if (beforeDuel)
            {
                var figure = luciusDialogueStage.AddComponent<DarklightLuciusView>();
                var towardPlayer = (Vector2)lab.Player.transform.position - luciusFoot;
                figure.PresentPose("Idle", DarklightCharacterView.DirectionIndex(towardPlayer), 0);
            }

            if (DarklightRemaster.QualityLevel > 0 &&
                !ReducedFlashes && PlayerPrefs.GetInt("Darklight.Atmosphere", 1) == 1)
            {
                var source = new GameObject("Luz do reencontro");
                source.transform.SetParent(luciusDialogueStage.transform, false);
                source.transform.localPosition = new Vector3(-.50f, 1.24f);
                var light = reunionLight = source.AddComponent<Light2D>();
                light.lightType = Light2D.LightType.Point;
                light.color = beforeDuel ? new Color(.66f,.80f,1f) :
                    Progress.luciusFate > 0 ? new Color(.70f,.88f,1f) : new Color(.70f,.64f,.90f);
                light.intensity = beforeDuel ? .36f : .25f;
                light.pointLightInnerRadius = .28f;
                light.pointLightOuterRadius = 3.3f;
                light.falloffIntensity = .78f;
            }

            Speak(lines, () =>
            {
                ClearLuciusCinematic();
                next?.Invoke();
            });
        }

        void ClearLuciusCinematic()
        {
            luciusDialogueStaged = false;
            reunionLight=null;
            if (luciusDialogueStage == null) return;
            luciusDialogueStage.SetActive(false);
            Destroy(luciusDialogueStage);
            luciusDialogueStage = null;
        }

        internal bool TryLuciusCinematicFrame(out Vector2 focus, out float height)
        {
            focus = default;
            height = DarklightLabCamera.GameplayHalfHeight;
            if (!LuciusCinematicAudioActive || luciusDialogueStage == null || lab?.Player == null)
                return false;

            Vector2 fabius = lab.Player.transform.position;
            string line = dialogue[dialogueIndex];
            float bias = line.StartsWith("LUCIUS|", StringComparison.Ordinal) ? .62f : .39f;
            bool restrained=ReducedFlashes || PlayerPrefs.GetInt("Darklight.Shake",1)==0;
            bool finalBeat=reunionBeforeDuel && dialogueIndex==dialogue.Length-1;
            if(restrained||finalBeat||line.StartsWith("NERO|",StringComparison.Ordinal))bias=.5f;
            if(reunionLight!=null)
            {
                float target=finalBeat&&!restrained?.47f:reunionBeforeDuel?.36f:.25f;
                reunionLight.intensity=Mathf.MoveTowards(reunionLight.intensity,target,.35f*Time.unscaledDeltaTime);
            }
            focus = Vector2.Lerp(fabius, luciusDialogueAnchor, bias) + Vector2.up * .49f;
            Vector2 gap = luciusDialogueAnchor - fabius;
            float aspect = Mathf.Max(.8f, lab.WorldCamera.aspect);
            // Keep both brothers in frame. Widen on the final line before control returns.
            float minimum=restrained?3.52f:finalBeat?4.05f:3.52f;
            height = Mathf.Max(minimum, Mathf.Max(Mathf.Abs(gap.y) * .64f + 1.45f,
                Mathf.Abs(gap.x) * .64f / aspect + 1.20f));
            return true;
        }
    }
}
