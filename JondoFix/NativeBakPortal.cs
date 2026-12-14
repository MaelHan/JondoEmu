using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppCore.UILogic.Components;
using MelonLoader;
using UnityEngine;
using UnityEngine.UIElements;

namespace JondoFix
{
    /// <summary>
    /// In-client private BaK pages for the native game's two links to dofus.com.
    /// Prices and daily course are read from real local player trade receipts;
    /// no official Ankama exchange is queried and no fake quote is ever shown.
    /// The original BaK tabs, bids, native shop and gift delivery remain intact.
    /// </summary>
    internal static class NativeBakPortal
    {
        private const string CoursePath = "/fr/achat-kamas/cours-kama-ogrines";
        private const string BankPath = "/fr/achat-kamas/banque-ogrines-kamas";
        private const string Endpoint = "http://127.0.0.1:8888/json/Dofus/v3/Bak/";
        private static readonly HttpClient Http = new HttpClient(new HttpClientHandler
            { AllowAutoRedirect = false, UseProxy = false })
            { Timeout = TimeSpan.FromSeconds(14) };
        private static readonly Color Ink = new Color(.105f, .115f, .18f, 1f);
        private static readonly Color Panel = new Color(.17f, .195f, .30f, 1f);
        private static readonly Color Gold = new Color(.80f, .74f, .29f, 1f);
        private static readonly Color Muted = new Color(.71f, .76f, .85f, 1f);
        private static VisualElement _host, _portal, _body;
        private static int _generation;
        private static bool _pending;
        private static string _screen, _tokenSnapshot;
        private static long _confirmCancel;
        private static long _server = 290;

        internal static bool OpenLink(string link)
        {
            if (!JondoFixMod.UseLocalRedirect || !Uri.TryCreate(link, UriKind.Absolute, out var url)
                || url.Scheme != Uri.UriSchemeHttps || url.Host != "www.dofus.com"
                || (url.AbsolutePath != CoursePath && url.AbsolutePath != BankPath))
                return false;

            try
            {
            // Do not suppress a link when the player's native BaK is not visible:
            // a global URL patch must not trap an unrelated web action.
            var native = FindNativeBak();
            if (native == null) return false;
            _screen = url.AbsolutePath == CoursePath ? "course" : "bank";
            _server = long.TryParse(Environment.GetEnvironmentVariable("JONDO_SERVER_ID"),
                NumberStyles.None, CultureInfo.InvariantCulture, out var configured)
                && configured > 0 && configured <= 100000 ? configured : 290;
            _confirmCancel = 0;
            RemovePortal();
            // The previous portal teardown deliberately releases its old parent.
            // Rebind after removal so the new overlay attaches to the live native BaK tab.
            _host = native;
            _portal = new VisualElement { name = "NativeBakPrivatePortal" };
            _portal.style.position = new StyleEnum<Position>(Position.Absolute);
            _portal.style.top = new StyleLength(0f);
            _portal.style.left = new StyleLength(0f);
            _portal.style.right = new StyleLength(0f);
            _portal.style.bottom = new StyleLength(0f);
            _portal.style.paddingLeft = new StyleLength(20f);
            _portal.style.paddingRight = new StyleLength(20f);
            _portal.style.paddingTop = new StyleLength(14f);
            _portal.style.paddingBottom = new StyleLength(14f);
            _portal.style.backgroundColor = new StyleColor(Ink);

            var header = Row();
            header.style.alignItems = new StyleEnum<Align>(Align.Center);
            header.Add(Label(_screen == "course" ? "COURS DE L'OGRINE" : "MA BANQUE KAMAS / OGRINES", true));
            header.Add(Space());
            header.Add(Button("ACTUALISER", Refresh));
            header.Add(Button("RETOUR À LA BOURSE", RemovePortal));
            _portal.Add(header);
            _body = new ScrollView(ScrollViewMode.Vertical) { name = "NativeBakPortalContent" };
            _body.style.flexGrow = new StyleFloat(1);
            _body.style.marginTop = new StyleLength(12f);
            _portal.Add(_body);
            _host.Add(_portal);
            ShowMessage("Lecture du marché de notre serveur…");
            Refresh();
            return true;
            }
            catch (Exception ex)
            {
                // A failed in-client page must not crash the Unity OpenURL callback.
                // Never log a sensitive URL/query, credential or account identifier.
                MelonLogger.Warning("[NativeBakPortal] Unable to open local BaK page: " +
                    ex.GetType().Name);
                RemovePortal();
                return false;
            }
        }

        private static VisualElement FindNativeBak()
        {
            var documents = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<UIDocument>());
            for (int i = 0; i < documents.Length; i++)
            {
                var root = documents[i]?.TryCast<UIDocument>()?.rootVisualElement;
                if (root == null || root.panel == null) continue;
                var found = Find(root, "bakTab", 0);
                if (found != null && Shown(found)) return found;
            }
            return null;
        }

        private static VisualElement Find(VisualElement node, string name, int depth)
        {
            if (node == null || depth > 30 || !NodeShown(node)) return null;
            if (node.name == name) return node;
            for (int i = 0; i < node.hierarchy.childCount; i++)
            {
                var found = Find(node.hierarchy.ElementAt(i), name, depth + 1);
                if (found != null) return found;
            }
            return null;
        }

        private static bool NodeShown(VisualElement node)
        {
            var style = node.resolvedStyle;
            return style.display != DisplayStyle.None && style.visibility != Visibility.Hidden
                && style.opacity > 0f;
        }
        private static bool Shown(VisualElement node)
        {
            for (var n = node; n != null; n = n.parent)
                if (!NodeShown(n)) return false;
            return node != null;
        }

        private static void RemovePortal()
        {
            _generation++;
            _pending = false;
            _confirmCancel = 0;
            try { _portal?.RemoveFromHierarchy(); } catch { }
            _portal = null;
            _body = null;
            _host = null;
        }

        private static VisualElement Row()
        {
            var row = new VisualElement();
            row.style.flexDirection = new StyleEnum<FlexDirection>(FlexDirection.Row);
            row.style.alignItems = new StyleEnum<Align>(Align.Center);
            row.style.marginBottom = new StyleLength(10f);
            return row;
        }

        private static VisualElement Space()
        {
            var space = new VisualElement();
            space.style.flexGrow = new StyleFloat(1f);
            return space;
        }

        private static DofusLabel Label(string text, bool bold = false, Color? color = null)
        {
            var label = AdminItemsUi.Label(text, bold);
            label.style.color = new StyleColor(color ?? Color.white);
            label.style.marginRight = new StyleLength(14f);
            return label;
        }

        private static VisualElement Button(string text, Action onClick)
        {
            var button = new VisualElement { name = "NativeBakPortalAction" };
            button.style.paddingTop = new StyleLength(9f);
            button.style.paddingBottom = new StyleLength(9f);
            button.style.paddingLeft = new StyleLength(15f);
            button.style.paddingRight = new StyleLength(15f);
            button.style.marginRight = new StyleLength(8f);
            button.style.backgroundColor = new StyleColor(Panel);
            button.style.borderTopLeftRadius = new StyleLength(5f);
            button.style.borderBottomLeftRadius = new StyleLength(5f);
            button.style.borderTopRightRadius = new StyleLength(5f);
            button.style.borderBottomRightRadius = new StyleLength(5f);
            button.Add(Label(text, true, Gold));
            button.AddManipulator(new Clickable(AdminItemsUi.Do(onClick)).Cast<IManipulator>());
            return button;
        }

        private static void ShowMessage(string text)
        {
            if (_body == null) return;
            _body.Clear();
            _body.Add(Label(text, false, Muted));
        }

        private static void Refresh()
        {
            if (_portal == null || _pending) return;
            string token = NativeShop.LocalToken;
            if (string.IsNullOrWhiteSpace(token))
            {
                ShowMessage("Votre session a expiré. Reconnectez-vous au serveur privé.");
                return;
            }
            int generation = ++_generation;
            _pending = true;
            _tokenSnapshot = token;
            ShowMessage("Actualisation des données de notre serveur…");
            string screen = _screen;
            long server = _server;
            _ = Task.Run(async () =>
            {
                try
                {
                    if (screen == "course")
                    {
                        using var data = await RequestAsync("Rate/GetHistory?serverId=" + server + "&days=30", token);
                        var course = ParseCourse(data.RootElement);
                        NativeShop.PostOnUnity(() => Finish(generation, token, () => RenderCourse(course)));
                    }
                    else
                    {
                        using var offers = await RequestAsync("Bid/GetAccountBids", token);
                        using var buffer = await RequestAsync("BufferKamasList?server=" + server, token);
                        var bank = ParseBank(offers.RootElement, buffer.RootElement);
                        NativeShop.PostOnUnity(() => Finish(generation, token, () => RenderBank(bank)));
                    }
                }
                catch (Exception ex)
                {
                    // Error types only: never print query strings, response bodies or credentials.
                    string error = ex is UnauthorizedAccessException
                        ? "Session boutique expirée. Reconnectez-vous."
                        : "Impossible de charger les données du serveur privé (" + ex.GetType().Name + ").";
                    NativeShop.PostOnUnity(() => Finish(generation, token, () => ShowMessage(error)));
                }
            });
        }

        private static void Finish(int generation, string token, Action render)
        {
            if (generation != _generation || _portal == null) return;
            _pending = false;
            if (!string.Equals(token, NativeShop.LocalToken, StringComparison.Ordinal))
            {
                RemovePortal();
                return;
            }
            try { render(); }
            catch (Exception ex)
            {
                ShowMessage("Données de la Bourse indisponibles (" + ex.GetType().Name + ").");
            }
        }

        private static async Task<JsonDocument> RequestAsync(string route, string token, object payload = null)
        {
            if (string.IsNullOrWhiteSpace(token))
                throw new UnauthorizedAccessException();
            using var request = new HttpRequestMessage(payload == null ? HttpMethod.Get : HttpMethod.Post,
                Endpoint + route);
            request.Headers.TryAddWithoutValidation("apikey", token);
            if (payload != null)
                request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(14));
            using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead,
                deadline.Token).ConfigureAwait(false);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                throw new UnauthorizedAccessException();
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > 1_048_576)
                throw new HttpRequestException("Native BaK returned an unsuccessful status.");
            string data = await response.Content.ReadAsStringAsync(deadline.Token).ConfigureAwait(false);
            if (data.Length > 1_048_576) throw new InvalidOperationException("Response limit exceeded.");
            return JsonDocument.Parse(data, new JsonDocumentOptions { MaxDepth = 12 });
        }

        private static long Number(JsonElement item, string field)
            => item.TryGetProperty(field, out var number) && number.ValueKind == JsonValueKind.Number
                ? number.GetInt64() : 0;
        private static string Text(JsonElement item, string field)
            => item.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString() : "";

        private sealed class Course
        {
            public long Ask, Bid, Average;
            public readonly List<(string Date, long Rate, long Trades, long Ogrines)> Days = new();
        }

        private static Course ParseCourse(JsonElement root)
        {
            var result = new Course
            {
                Ask = Number(root, "ask"), Bid = Number(root, "bid"), Average = Number(root, "average")
            };
            foreach (var day in root.GetProperty("days").EnumerateArray())
            {
                if (result.Days.Count >= 90) break;
                result.Days.Add((Text(day, "date"), Number(day, "rate"),
                    Number(day, "trades"), Number(day, "ogrines")));
            }
            return result;
        }

        // Unity's bundled runtime may run with invariant globalization, where
        // CultureInfo.GetCultureInfo("fr-FR") throws CultureNotFoundException.
        private static string Format(long number) =>
            number.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");

        private static void RenderCourse(Course course)
        {
            if (_body == null) return;
            _body.Clear();
            _body.Add(Label("Cours calculés à partir des offres et transactions de notre serveur privé.",
                false, Muted));
            var summary = Row();
            summary.Add(Label("ACHAT : " + Format(course.Ask) + " K/OG", true, Gold));
            summary.Add(Label("VENTE : " + Format(course.Bid) + " K/OG", true));
            summary.Add(Label("MOYENNE (7 J) : " + Format(course.Average) + " K/OG", true));
            _body.Add(summary);
            _body.Add(Label("Historique réel des transactions — 30 derniers jours", true));
            long peak = 1;
            foreach (var day in course.Days) peak = Math.Max(peak, day.Rate);
            int traded = 0;
            foreach (var day in course.Days)
            {
                if (day.Trades == 0) continue;
                traded++;
                var row = Row();
                row.Add(Label(day.Date, false, Muted));
                var graphic = new VisualElement { name = "NativeBakCourseBar" };
                graphic.style.height = new StyleLength(11f);
                graphic.style.width = new StyleLength(20f + (float)(day.Rate / (double)peak * 210));
                graphic.style.backgroundColor = new StyleColor(Gold);
                graphic.style.marginRight = new StyleLength(14f);
                row.Add(graphic);
                row.Add(Label(Format(day.Rate) + " K/OG — " + day.Trades +
                    " transaction(s), " + Format(day.Ogrines) + " Ogrines"));
                _body.Add(row);
            }
            if (traded == 0)
                _body.Add(Label("Aucune transaction sur les 30 derniers jours. Le cours sera calculé " +
                    "à partir des échanges réels, sans valeur fictive.", false, Muted));
            _body.Add(Label("Les prix peuvent évoluer dès qu'un joueur publie ou accepte une offre.", false, Muted));
        }

        private sealed class Bank
        {
            public long BufferKamas;
            public readonly List<(long Id, string Status, string Side, long Rate, long Remaining)> Offers = new();
        }

        private static Bank ParseBank(JsonElement bids, JsonElement buffer)
        {
            var result = new Bank();
            if (buffer.ValueKind == JsonValueKind.Array && buffer.GetArrayLength() > 0)
                result.BufferKamas = Number(buffer[0], "amount");
            if (bids.ValueKind == JsonValueKind.Array)
                foreach (var bid in bids.EnumerateArray())
                {
                    if (result.Offers.Count >= 200) break;
                    result.Offers.Add((Number(bid, "id"), Text(bid, "current_status"),
                        Number(bid, "sale_article_id") == 2 ? "Ogrines" : "Kamas",
                        Number(bid, "rate"), Number(bid, "sale_remaining")));
                }
            return result;
        }

        private static void RenderBank(Bank bank)
        {
            if (_body == null) return;
            _body.Clear();
            _body.Add(Label("Réserves et offres de votre compte sur ce serveur uniquement.", false, Muted));
            _body.Add(Label("Kamas disponibles en banque de Bourse : " + Format(bank.BufferKamas), true, Gold));
            _body.Add(Label("La Bourse native permet de récupérer les Kamas disponibles.", false, Muted));
            _body.Add(Label("MES OFFRES", true));
            if (bank.Offers.Count == 0)
                _body.Add(Label("Aucune offre créée pour ce compte.", false, Muted));
            foreach (var offer in bank.Offers)
            {
                var row = Row();
                string status = offer.Status == "ACTIVE" ? "EN COURS" : offer.Status == "SOLD"
                    ? "VENDUE" : "ANNULÉE";
                row.Add(Label("#" + offer.Id + " • " + offer.Side + " • " +
                    Format(offer.Remaining) + " restant • " +
                    Format(offer.Rate) + " K/OG • " + status));
                if (offer.Status == "ACTIVE")
                {
                    long id = offer.Id;
                    row.Add(Button(_confirmCancel == id ? "CONFIRMER L'ANNULATION" : "ANNULER",
                        () => Cancel(id)));
                }
                _body.Add(row);
            }
            _body.Add(Label("Les fonds non échangés sont restitués lorsqu'une offre est annulée.", false, Muted));
        }

        private static void Cancel(long bidId)
        {
            if (bidId <= 0 || _pending) return;
            if (_confirmCancel != bidId)
            {
                _confirmCancel = bidId;
                Refresh();
                return;
            }
            _confirmCancel = 0;
            string token = NativeShop.LocalToken;
            int generation = ++_generation;
            _pending = true;
            ShowMessage("Annulation de l'offre en cours…");
            _ = Task.Run(async () =>
            {
                try
                {
                    using var response = await RequestAsync("Bid/CancelBid", token, new { id = bidId });
                    if (Number(response.RootElement, "id") != bidId)
                        throw new InvalidOperationException("Unexpected offer receipt.");
                    NativeShop.PostOnUnity(() =>
                    {
                        if (generation != _generation || _portal == null) return;
                        _pending = false;
                        Refresh();
                    });
                }
                catch (Exception ex)
                {
                    string message = "Annulation non confirmée (" + ex.GetType().Name +
                        "). Actualisez pour vérifier l'état de votre offre.";
                    NativeShop.PostOnUnity(() => Finish(generation, token, () => ShowMessage(message)));
                }
            });
        }
    }

    [HarmonyPatch(typeof(UnityEngine.Application), nameof(UnityEngine.Application.OpenURL), typeof(string))]
    internal static class NativeBakInGameLinks
    {
        // The global test browser blocker must not consume the two known private
        // Bourse links before they reach our in-client overlay.
        [HarmonyPriority(Priority.First + 100)]
        private static bool Prefix(string __0) => !NativeBakPortal.OpenLink(__0);
    }
}
