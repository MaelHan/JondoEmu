using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2CppCore.UILogic.Components;
using Il2CppCore.UILogic.Components.Tooltips.Builder;
using MelonLoader;
using UnityEngine;
using UnityEngine.UIElements;

namespace JondoFix
{
    // Display follows the observed player's actual rendered form. The server alone
    // authorizes Lion/Eagle; no account lookup, local-role inference or HTTP is involved.
    [HarmonyPatch(typeof(CharacterTooltipBuilder), nameof(CharacterTooltipBuilder.SetupViewWithContent))]
    public static class StaffBadge
    {
        private const string Section = "JondoLocalStaffBadge";
        private const string Caption = "ANKAMA - Dofus Infinite";
        private const int LionBones = 9530, EagleBones = 705;
        private const string Mark = "iVBORw0KGgoAAAANSUhEUgAAACQAAAAkCAYAAADhAJiYAAAEWklEQVR4nO2Y22scVRzHP+fMzm6y2Ww2JCbFG9qSQqPQPmjBy0tiUVCqEG1EKL6ItPRBfRAC4kv9AxqLPgiC+FD7EMFig6KiFrGtiD5FaGramthik7S5bLObzbqXGTlnZ7I7s7OT7ZMr+IPh7JnzOyff3/d3OxNhmqZNC4mkxUTSYiJpMZG0mEhaTCK1k32xJNujMWyhoNoIBdd5hLRBuL8r63pNuHP3sTffCQMKlsXklSwL6+XbB3Sws4fHE50QsREREBFba9SO6r27jrG1niVtLqYLLKxv3D6gvLQCwfyQzbBYKmIYQoNwmVAMKCZsCfGYYOieOMmI9IDOWxYlu1LqIhKefaCDqCn0vrNX8lxbLTUGpN0RYPH712/y61q4hV1Ryed9d9OVjFUZVKNVcauSNlMw/nwvHXGh11//dIkTP2UbA9IWB9AvhXNiiGiNWne6o+XEnvsHo2yuR836c3yAgmNBbI2noqMNqoLR55Sr+y0Lflv4m4TD0MJafaB7XeZjSDiH11oYCsrwgVHnUd2fK9qMfriIEAIpYHXd2gpQg2wSTfRfEQBGzVUJqDFobUOd1fi8gKCuT+2ibbO3p52XdnTpeTQi+PJali/mstzfZTJ3q7jJkAdMBCKGTcGyua83wlv7UxRtq5KlBkgDLvxV4L3JbFhQ19eZMjCYijI6kNQ7Jq+ucW4+x+E9KUZ2JTjw2XXKyjOGF4w65/JikT+Xi+zoNznwSLwuRr+dkuGAAoueQFfvsrR5d2qZjy6kObQnxWt7u5nNFqoO8IE5N7fB2KkVMvmK64ISRlXy0BgKrMACSti8/csNTvx+i/HhPl58MOlU4lqDqmBOTWU59MkSh4c7SW9YXJwv1ieM0lckeKPGNwtoB7GI4PRsholLaxwbqoLRespNTlAbpmLR4tiZNG9MLHPkiSRHX0jpyqy1/GD0GBLUUb2hvjgibAwpOL6vj2d2JuqySTdTldZli3e+WuXj8xmOjnTzyrDSrWm4fjBqHgbo/GqOFbuke5Pbs0wT5tdLPLStjacHOupT27BRLS6dt3j15E3+WCoxvKuNroTg5M9ZDANm5ktEHGM9YNQ7BbYRoA8ur9BIBu+IUZQV93lS22FI9U8FRsn303n91Mpjg9F6MC7DDWMoRGwRUPTcSt6MaJf5wDiMbQnoqXs72L894T1PNABjNInHX8kbMORNe2B0oJPxoX7yWLT/KJiYzlSh+8C4MdEMR0on8DIXxtDOVJQ3H+5BmtDRLjm4uxPT1VAM+WLAHZsBpK9FQTdLGcLQTLrA2NkbHH+yj0yuzNh3SxSt4Bhwx7t6DcZf7iZXshCGqFjs3igdVi1s7uyXwdfcrVx25mqOI18vspIvM32z4ImBaFt9YCbbJCOPVntUYGqH3LnjCe/dRjT7bb8tafDc7jixmFMFna8OHawhXyG6zrhz4Z2rbj8zW+L0NzWG///Phv/al6ukxUTSYiJpMZH/NgC//APoi7TdIzX/gwAAAABJRU5ErkJggg==";
        private static Texture2D _mark;
        private static readonly List<CharacterTooltipBuilder> Visible = new List<CharacterTooltipBuilder>();
        private static float _nextRefresh;
        private static bool _warned, _lionTraced, _eagleTraced;
        private static string _lastDetection;
        private static int _detectionTraces;

        // Class1 already calls Tick on the Unity thread. Recheck visible banners so a
        // form ending while its tooltip stays open removes the line immediately.
        public static void Tick()
        {
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.25f;
            for (int i = Visible.Count - 1; i >= 0; i--)
            {
                try
                {
                    var builder = Visible[i];
                    if (builder?.root?.panel == null || !Refresh(builder)) Visible.RemoveAt(i);
                }
                catch (Exception ex)
                {
                    Warn(ex);
                    Visible.RemoveAt(i);
                }
            }
        }

        private static void Postfix(CharacterTooltipBuilder __instance)
        {
            if (__instance?.root == null) return;
            try
            {
                if (!Refresh(__instance)) return;
                foreach (var builder in Visible)
                    if (builder.Pointer == __instance.Pointer) return;
                Visible.Add(__instance);
            }
            catch (Exception ex) { Warn(ex); }
        }

        private static int ObservedBones(CharacterTooltipBuilder builder)
        {
            var tooltip = builder.m_tooltipInfo;
            if (!JondoFixMod.UseLocalRedirect) return 0;
            bool world = tooltip != null && tooltip.isWorldPlayerTooltipTooltip;
            bool hasInfo = tooltip?.info != null;
            if (!world || !hasInfo)
            {
                TraceDetection(world, hasInfo, false, 0);
                return 0;
            }

            // Verified 3.6.10.11 metadata: info.fjyl is the observed actor ID, dlfk
            // is EntityService, xsx is TryGetEntity, dgdb is its EntityAnimator,
            // fhtm is the current EntityLook and fhpk is that look's bones ID.
            // Use this actor, never the local player. NPC tooltips are excluded above.
            var entities = builder.m_entityDependencyProvider?.dlfk;
            if (entities == null || !entities.xsx(tooltip.info.fjyl, out var actor) || actor == null)
            {
                TraceDetection(true, true, false, 0);
                return 0;
            }
            int bones = actor.dgdb?.fhtm?.fhpk ?? 0;
            TraceDetection(true, true, true, bones);
            return bones;
        }

        private static void TraceDetection(bool world, bool hasInfo, bool foundActor, int bones)
        {
            if (_detectionTraces >= 6) return;
            string state = "world=" + world + ", entityInfo=" + hasInfo +
                ", actorFound=" + foundActor + ", bones=" + bones;
            if (state == _lastDetection) return;
            _lastDetection = state;
            _detectionTraces++;
            MelonLogger.Msg("[JondoFix] Staff form detection: " + state + ".");
        }

        private static bool Refresh(CharacterTooltipBuilder builder)
        {
            var root = builder.root;
            var previous = UQueryExtensions.Q(root, Section, (string)null);
            int bones = ObservedBones(builder);
            if (bones != LionBones && bones != EagleBones)
            {
                previous?.RemoveFromHierarchy();
                return false;
            }
            if (previous != null) return true;
            var texts = UQueryExtensions.Q(root, "ctr_texts", (string)null);
            if (texts == null) return false;

            var row = new VisualElement { name = Section, pickingMode = PickingMode.Ignore };
            row.style.flexDirection = new StyleEnum<FlexDirection>(FlexDirection.Row);
            row.style.alignItems = new StyleEnum<Align>(Align.Center);
            row.style.justifyContent = new StyleEnum<Justify>(Justify.Center);
            row.style.marginBottom = new StyleLength(3f);

            if (_mark == null)
            {
                var image = new Texture2D(36, 36, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(image, Convert.FromBase64String(Mark), true))
                {
                    UnityEngine.Object.Destroy(image);
                    throw new InvalidOperationException("Staff form mark could not be decoded");
                }
                _mark = image;
            }
            var icon = new VisualElement { name = "JondoStaffFormIcon", pickingMode = PickingMode.Ignore };
            icon.style.backgroundImage = new StyleBackground(_mark);
            icon.style.width = new StyleLength(20f);
            icon.style.height = new StyleLength(20f);
            icon.style.marginRight = new StyleLength(4f);
            row.Add(icon);
            var label = new DofusLabel
            {
                name = "JondoStaffFormCaption", text = Caption, pickingMode = PickingMode.Ignore
            };
            label.style.fontSize = new StyleLength(12f);
            label.style.unityFontStyleAndWeight = new StyleEnum<FontStyle>(FontStyle.Normal);
            label.style.color = new StyleColor(Color.white);
            row.Add(label);
            texts.Insert(0, row);

            // Leave the native name and any ordinary equipped title entirely intact.
            if (bones == LionBones && !_lionTraced)
            {
                _lionTraced = true;
                MelonLogger.Msg("[JondoFix] Staff form banner shown for observed player Lion (bones9530).");
            }
            if (bones == EagleBones && !_eagleTraced)
            {
                _eagleTraced = true;
                MelonLogger.Msg("[JondoFix] Staff form banner shown for observed player Eagle (bones705).");
            }
            return true;
        }

        private static void Warn(Exception exception)
        {
            if (_warned) return;
            _warned = true;
            MelonLogger.Warning("[JondoFix] Could not update the staff form banner: " + exception.Message);
        }
    }
}
