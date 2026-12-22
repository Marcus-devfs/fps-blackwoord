using System.Collections;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Realism &amp; Immersion 1.0, a short check (no gameplay validation): the voice manifest loads, story and ambient clips
    /// load, a dialogue line plays and moves the lips, a bark plays in 3D; Harper's body exists, third person moves the
    /// camera behind the shoulder and first person puts it back; skin uses the detail template.
    /// </summary>
    public partial class SmokeTest
    {
        static void RealFail(string msg) => Debug.LogError("TLC_SMOKE realism " + msg);

        static IEnumerator RealismCheck()
        {
            var P = PlayerController.I;
            if (P == null) yield break;
            // ---- voices
            if (VoiceDirector.I == null) { RealFail("VoiceDirector ausente"); yield break; }
            int story = Voice.StoryCount;
            Debug.Log("TLC_SMOKE realism voice story=" + story + " barkGroups=" + Voice.Barks.Count + " convs=" + Voice.Convs.Count);
            if (story < 100) RealFail("poucas falas da história no manifesto: " + story);
            // only ElevenLabs takes are in the game (the robotic Kokoro takes were taken out): a Ruth line that has one
            const string RuthVoiced = "A gente, Harper? Eu sou xerife de Blackwood. Você é que é do estado. ...Mas eu levo o café.";
            var c = Voice.Story(StoryContent.Sheriff, RuthVoiced);
            Debug.Log("TLC_SMOKE realism clip ruth=" + (c != null ? c.length.ToString("0.0") + "s freq=" + c.frequency : "null"));
            if (c == null) RealFail("fala da xerife sem áudio");
            int civ = 0, miss = 0; string barkPreset = null, barkGroup = null;
            var presets = new System.Collections.Generic.List<string>(Voice.Pool("civ_m")); presets.AddRange(Voice.Pool("civ_f"));
            foreach (var kv in Voice.Barks)
                foreach (var pr in presets)
                    foreach (var t in kv.Value)
                    {
                        if (Voice.Clip(pr, t) != null) { civ++; if (barkPreset == null) { barkPreset = pr; barkGroup = kv.Key; } }
                        else miss++;
                    }
            Debug.Log("TLC_SMOKE realism civilian bark clips=" + civ + " missing(legenda)=" + miss + " test=" + barkPreset + " " + barkGroup);
            if (civ == 0) RealFail("nenhuma fala ambiente de civil com áudio");
            // a dialogue line plays (the box itself is driven by the existing dialogue checks)
            int played0 = VoiceDirector.Played;
            VoiceDirector.DialogueLine(StoryContent.Sheriff, RuthVoiced);
            float maxLevel = 0f;
            for (int i = 0; i < 40; i++) { yield return null; maxLevel = Mathf.Max(maxLevel, VoiceDirector.DialogueLevel); }
            VoiceDirector.DialogueClosed();
            Debug.Log("TLC_SMOKE realism dialogue played=" + (VoiceDirector.Played - played0) + " lipLevel=" + maxLevel.ToString("0.00"));
            if (VoiceDirector.Played == played0) RealFail("diálogo não tocou");
            // a 3D bark from a nearby stand-in
            var dummy = new GameObject("VozTeste").transform; dummy.position = P.transform.position + P.transform.forward * 3f;
            bool barked = barkPreset != null && VoiceDirector.I.Bark(dummy, null, "Teste", barkPreset, barkGroup, 2, 0f);
            for (int i = 0; i < 10; i++) yield return null;
            Debug.Log("TLC_SMOKE realism bark=" + barked + " speaking=" + VoiceDirector.I.Speaking("Teste"));
            if (!barked) RealFail("fala ambiente não tocou");
            Object.Destroy(dummy.gameObject);
            // ---- Harper's body and the two views
            var pv = PlayerView.I;
            if (pv == null) { RealFail("PlayerView ausente"); yield break; }
            for (int i = 0; i < 5; i++) yield return null;
            bool body = pv.Anim != null;
            Debug.Log("TLC_SMOKE realism body=" + body);
            if (!body) RealFail("corpo da Harper ausente");
            bool was = PlayerView.Third;
            if (!was) pv.Toggle();
            for (int i = 0; i < 20; i++) yield return null;
            float back = P.cam != null && P.head != null ? Vector3.Distance(P.cam.transform.position, P.head.position) : 0f;
            Debug.Log("TLC_SMOKE realism third camBack=" + back.ToString("0.00") + " viewCam=" + (P.viewCam != null && P.viewCam.enabled));
            if (back < 0.1f) RealFail("terceira pessoa não afastou a câmera");
            pv.Toggle();
            for (int i = 0; i < 5; i++) yield return null;
            float fp = P.cam != null ? P.cam.transform.localPosition.magnitude : 0f;
            Debug.Log("TLC_SMOKE realism first camLocal=" + fp.ToString("0.000"));
            if (fp > 0.01f) RealFail("primeira pessoa não voltou a câmera");
            if (was && !PlayerView.Third) pv.Toggle();
            // ---- skin material
            var skin = Resources.Load<Material>("Generated/Mat_Skin");
            Debug.Log("TLC_SMOKE realism skinTemplate=" + (skin != null) + " detail=" + (skin != null && skin.IsKeywordEnabled("_DETAIL_MULX2")));
            if (skin == null) RealFail("modelo de material de pele ausente");
            Debug.Log("TLC_SMOKE realism done");
        }
    }
}
