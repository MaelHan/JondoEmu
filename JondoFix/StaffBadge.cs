using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using HarmonyLib;
using Il2CppCore.UILogic.Components;
using Il2CppCore.UILogic.Components.Tooltips.Builder;
using MelonLoader;
using UnityEngine;
using UnityEngine.UIElements;

namespace JondoFix
{
    // Local emulator only. The badge is not a guild and grants no membership or privileges.
    // The icon silhouette is the installed client's ankama.png, colored in the legacy palette.
    [HarmonyPatch(typeof(CharacterTooltipBuilder), nameof(CharacterTooltipBuilder.SetupViewWithContent))]
    public static class StaffBadge
    {
        private const string Section = "JondoLocalStaffBadge";
        private const string Mark = "iVBORw0KGgoAAAANSUhEUgAAACQAAAAkCAYAAADhAJiYAAAEWklEQVR4nO2Y22scVRzHP+fMzm6y2Ww2JCbFG9qSQqPQPmjBy0tiUVCqEG1EKL6ItPRBfRAC4kv9AxqLPgiC+FD7EMFig6KiFrGtiD5FaGramthik7S5bLObzbqXGTlnZ7I7s7OT7ZMr+IPh7JnzOyff3/d3OxNhmqZNC4mkxUTSYiJpMZG0mEhaTCK1k32xJNujMWyhoNoIBdd5hLRBuL8r63pNuHP3sTffCQMKlsXklSwL6+XbB3Sws4fHE50QsREREBFba9SO6r27jrG1niVtLqYLLKxv3D6gvLQCwfyQzbBYKmIYQoNwmVAMKCZsCfGYYOieOMmI9IDOWxYlu1LqIhKefaCDqCn0vrNX8lxbLTUGpN0RYPH712/y61q4hV1Ryed9d9OVjFUZVKNVcauSNlMw/nwvHXGh11//dIkTP2UbA9IWB9AvhXNiiGiNWne6o+XEnvsHo2yuR836c3yAgmNBbI2noqMNqoLR55Sr+y0Lflv4m4TD0MJafaB7XeZjSDiH11oYCsrwgVHnUd2fK9qMfriIEAIpYHXd2gpQg2wSTfRfEQBGzVUJqDFobUOd1fi8gKCuT+2ibbO3p52XdnTpeTQi+PJali/mstzfZTJ3q7jJkAdMBCKGTcGyua83wlv7UxRtq5KlBkgDLvxV4L3JbFhQ19eZMjCYijI6kNQ7Jq+ucW4+x+E9KUZ2JTjw2XXKyjOGF4w65/JikT+Xi+zoNznwSLwuRr+dkuGAAoueQFfvsrR5d2qZjy6kObQnxWt7u5nNFqoO8IE5N7fB2KkVMvmK64ISRlXy0BgKrMACSti8/csNTvx+i/HhPl58MOlU4lqDqmBOTWU59MkSh4c7SW9YXJwv1ieM0lckeKPGNwtoB7GI4PRsholLaxwbqoLRespNTlAbpmLR4tiZNG9MLHPkiSRHX0jpyqy1/GD0GBLUUb2hvjgibAwpOL6vj2d2JuqySTdTldZli3e+WuXj8xmOjnTzyrDSrWm4fjBqHgbo/GqOFbuke5Pbs0wT5tdLPLStjacHOupT27BRLS6dt3j15E3+WCoxvKuNroTg5M9ZDANm5ktEHGM9YNQ7BbYRoA8ur9BIBu+IUZQV93lS22FI9U8FRsn303n91Mpjg9F6MC7DDWMoRGwRUPTcSt6MaJf5wDiMbQnoqXs72L894T1PNABjNInHX8kbMORNe2B0oJPxoX7yWLT/KJiYzlSh+8C4MdEMR0on8DIXxtDOVJQ3H+5BmtDRLjm4uxPT1VAM+WLAHZsBpK9FQTdLGcLQTLrA2NkbHH+yj0yuzNh3SxSt4Bhwx7t6DcZf7iZXshCGqFjs3igdVi1s7uyXwdfcrVx25mqOI18vspIvM32z4ImBaFt9YCbbJCOPVntUYGqH3LnjCe/dRjT7bb8tafDc7jixmFMFna8OHawhXyG6zrhz4Z2rbj8zW+L0NzWG///Phv/al6ukxUTSYiJpMZH/NgC//APoi7TdIzX/gwAAAABJRU5ErkJggg==";
        private static Texture2D _mark;
        private static readonly ConcurrentQueue<Action> Pending = new ConcurrentQueue<Action>();
        private static readonly Dictionary<string, (DateTime expires, int rank)> Cache = new Dictionary<string, (DateTime, int)>();
        private static readonly HashSet<string> Asking = new HashSet<string>();
        private static readonly Dictionary<string, List<VisualElement>> Waiting = new Dictionary<string, List<VisualElement>>();

        public static void Tick()
        {
            while (Pending.TryDequeue(out var a))
                try { a(); } catch (Exception ex) { MelonLogger.Warning("[JondoFix] Staff badge: " + ex.Message); }
        }

        public static void Postfix(CharacterTooltipBuilder __instance)
        {
            if (!JondoFixMod.UseLocalRedirect || __instance == null) return;
            try
            {
                var root = __instance.root;
                if (root == null) return;
                UQueryExtensions.Q(root, Section, (string)null)?.RemoveFromHierarchy();
                string name = __instance.m_tooltipInfo?.name;
                if (string.IsNullOrEmpty(name) || !name.StartsWith("[") || !name.EndsWith("]")) return;
                var texts = UQueryExtensions.Q(root, "ctr_texts", (string)null);
                if (texts == null) return;
                var slot = new VisualElement { name = Section, pickingMode = PickingMode.Ignore };
                slot.style.display = new StyleEnum<DisplayStyle>(DisplayStyle.None);
                texts.Insert(0, slot);
                if (Cache.TryGetValue(name, out var saved) && saved.expires > DateTime.UtcNow)
                {
                    Fill(slot, saved.rank);
                    return;
                }
                string token = (Environment.GetEnvironmentVariable("JONDO_PLAYER_TOKEN") ??
                                Environment.GetEnvironmentVariable("JONDO_CONTROL_TOKEN") ?? "").Trim();
                if (token.Length == 0) return;
                if (!Waiting.TryGetValue(name, out var slots)) Waiting[name] = slots = new List<VisualElement>();
                slots.Add(slot);
                if (!Asking.Add(name)) return;
                var request = new Dictionary<string, object> { ["token"] = token, ["name"] = name };
                Task.Run(async () =>
                {
                    int rank = 0;
                    try
                    {
                        var (status, body) = await AdminItemsUi.PostAsync("staff/identity", request);
                        if (status == 200)
                        {
                            using var json = JsonDocument.Parse(body);
                            rank = json.RootElement.GetProperty("role").GetInt32();
                        }
                    }
                    catch (Exception) { }
                    Pending.Enqueue(() =>
                    {
                        Asking.Remove(name);
                        Cache[name] = (DateTime.UtcNow.AddSeconds(5), rank);
                        if (Waiting.TryGetValue(name, out var wait))
                        {
                            Waiting.Remove(name);
                            foreach (var target in wait)
                                if (target.panel != null && target.parent != null) Fill(target, rank);
                        }
                    });
                });
            }
            catch (Exception ex) { MelonLogger.Warning("[JondoFix] Staff tooltip: " + ex.Message); }
        }

        private static void Fill(VisualElement slot, int rank)
        {
            if (rank < 2 || rank > 5) return;
            slot.Clear();
            slot.style.display = new StyleEnum<DisplayStyle>(DisplayStyle.Flex);
            slot.style.flexDirection = new StyleEnum<FlexDirection>(FlexDirection.Row);
            slot.style.alignItems = new StyleEnum<Align>(Align.Center);
            slot.style.justifyContent = new StyleEnum<Justify>(Justify.Center);
            if (_mark == null)
            {
                _mark = new Texture2D(36, 36, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(_mark, Convert.FromBase64String(Mark), true))
                    throw new InvalidOperationException("Local staff mark could not be decoded");
            }
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.style.backgroundImage = new StyleBackground(_mark);
            icon.style.width = new StyleLength(23f);
            icon.style.height = new StyleLength(23f);
            icon.style.marginRight = new StyleLength(4f);
            slot.Add(icon);
            var label = new DofusLabel { text = "ANKAMA - Dofus Infinite", pickingMode = PickingMode.Ignore };
            label.style.fontSize = new StyleLength(11f);
            label.style.color = new StyleColor(Color.white);
            slot.Add(label);
            if (rank == 5)
            {
                var title = UQueryExtensions.Q(slot.parent, "lbl_title", (string)null)?.TryCast<DofusLabel>();
                if (title != null)
                {
                    title.text = "? Admin ?";
                    title.style.display = new StyleEnum<DisplayStyle>(DisplayStyle.Flex);
                    title.style.color = new StyleColor(new Color(0.25f, 0.8f, 0.45f, 1f));
                }
            }
        }
    }
}
