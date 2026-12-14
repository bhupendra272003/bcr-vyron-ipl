using System;
using UnityEngine;
namespace IPLLegends.Presentation
{
    /// <summary>Offline franchise kit palettes, including Rajputana's royal look and Assam's dark finish.</summary>
    public static class FranchiseKitStyleCatalog
    {
        public struct KitPalette
        {
            public readonly Color Primary, Secondary, Trim;
            public KitPalette(Color primary, Color secondary, Color trim) { Primary = primary; Secondary = secondary; Trim = trim; }
        }
        public static KitPalette Get(string code, bool away = false)
        {
            KitPalette p;
            switch ((code ?? "").Trim().ToUpperInvariant())
            {
                case "RR": p = new KitPalette(H("#101010"), H("#D4AF37"), H("#E5E4E2")); break;
                case "MI": p = new KitPalette(H("#004BA0"), H("#D1AB3E"), Color.white); break;
                case "CSK": p = new KitPalette(H("#F9CD05"), H("#0081C8"), Color.white); break;
                case "RCB": p = new KitPalette(H("#C8102E"), H("#111111"), H("#D4AF37")); break;
                case "SRH": p = new KitPalette(H("#F26522"), H("#111111"), Color.white); break;
                case "DC": p = new KitPalette(H("#17479E"), H("#EF1B23"), Color.white); break;
                case "GT": p = new KitPalette(H("#1C2C5B"), H("#B5A36A"), Color.white); break;
                case "AG": p = new KitPalette(H("#101820"), H("#173D32"), H("#D4AF37")); break;
                case "PBKS": p = new KitPalette(H("#ED1B24"), H("#D5A928"), Color.white); break;
                case "KKR": p = new KitPalette(H("#3A225D"), H("#D4AF37"), Color.white); break;
                default: p = new KitPalette(H("#142B52"), H("#F5B83D"), Color.white); break;
            }
            return away ? new KitPalette(Color.Lerp(p.Primary, Color.white, 0.78f), p.Secondary, p.Primary) : p;
        }
        public static void Apply(Renderer renderer, string code, bool away = false)
        {
            if (renderer == null) return;
            KitPalette p = Get(code, away);
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", p.Primary);
            block.SetColor("_Color", p.Primary);
            block.SetColor("_EmissionColor", p.Secondary * 0.06f);
            renderer.SetPropertyBlock(block);
        }
        private static Color H(string value)
        {
            Color color;
            if (!ColorUtility.TryParseHtmlString(value, out color)) throw new ArgumentException("Invalid kit color " + value);
            return color;
        }
    }
}