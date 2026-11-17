using System;
using System.Collections.Generic;
using Game.Logic.Tft;
using UnityEngine;

namespace Game.View.Tft
{
    /// <summary>Cached, readable pixel placeholders used only while final TFT art is missing.</summary>
    public static class TftPlaceholderArt
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly Color[] OriginColors =
        {
            new Color(0.18f, 0.48f, 0.78f), new Color(0.22f, 0.64f, 0.38f),
            new Color(0.48f, 0.30f, 0.62f), new Color(0.78f, 0.29f, 0.22f),
            new Color(0.64f, 0.48f, 0.18f), new Color(0.25f, 0.62f, 0.65f)
        };

        private static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
        {
            ['A'] = new[]{"01110","10001","11111","10001","10001"}, ['B'] = new[]{"11110","10001","11110","10001","11110"},
            ['C'] = new[]{"01111","10000","10000","10000","01111"}, ['D'] = new[]{"11110","10001","10001","10001","11110"},
            ['E'] = new[]{"11111","10000","11110","10000","11111"}, ['F'] = new[]{"11111","10000","11110","10000","10000"},
            ['G'] = new[]{"01111","10000","10111","10001","01111"}, ['H'] = new[]{"10001","10001","11111","10001","10001"},
            ['I'] = new[]{"11111","00100","00100","00100","11111"}, ['J'] = new[]{"00111","00010","00010","10010","01100"},
            ['K'] = new[]{"10001","10010","11100","10010","10001"}, ['L'] = new[]{"10000","10000","10000","10000","11111"},
            ['M'] = new[]{"10001","11011","10101","10001","10001"}, ['N'] = new[]{"10001","11001","10101","10011","10001"},
            ['O'] = new[]{"01110","10001","10001","10001","01110"}, ['P'] = new[]{"11110","10001","11110","10000","10000"},
            ['Q'] = new[]{"01110","10001","10101","10010","01101"}, ['R'] = new[]{"11110","10001","11110","10010","10001"},
            ['S'] = new[]{"01111","10000","01110","00001","11110"}, ['T'] = new[]{"11111","00100","00100","00100","00100"},
            ['U'] = new[]{"10001","10001","10001","10001","01110"}, ['V'] = new[]{"10001","10001","10001","01010","00100"},
            ['W'] = new[]{"10001","10001","10101","11011","10001"}, ['X'] = new[]{"10001","01010","00100","01010","10001"},
            ['Y'] = new[]{"10001","01010","00100","00100","00100"}, ['Z'] = new[]{"11111","00010","00100","01000","11111"},
            ['0'] = new[]{"01110","10011","10101","11001","01110"}, ['1'] = new[]{"00100","01100","00100","00100","01110"},
            ['2'] = new[]{"01110","10001","00010","00100","11111"}, ['3'] = new[]{"11110","00001","00110","00001","11110"},
            ['4'] = new[]{"10010","10010","11111","00010","00010"}, ['5'] = new[]{"11111","10000","11110","00001","11110"},
            ['6'] = new[]{"01111","10000","11110","10001","01110"}, ['7'] = new[]{"11111","00010","00100","01000","01000"},
            ['8'] = new[]{"01110","10001","01110","10001","01110"}, ['9'] = new[]{"01110","10001","01111","00001","11110"}
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            foreach (Sprite sprite in Cache.Values)
            {
                if (sprite == null) continue;
                Texture texture = sprite.texture;
                UnityEngine.Object.DestroyImmediate(sprite);
                if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
            }
            Cache.Clear();
        }

        private static Sprite Real(Func<Game.Data.TftDatabase, Sprite> pick)
        {
            Game.Data.TftDatabase db = TftArt.Database;
            return db != null ? pick(db) : null;
        }

        public static Sprite Champion(ChampionDef def)
        {
            Sprite real = def != null ? Real(db => db.ChampionSprite(def.Id)) : null;
            if (real != null) return real;
            if (def == null) return Solid("champion.unknown", 48, 48, Color.gray, true, "??");
            string key = "champion." + def.Id + "." + Localization.Language;
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;
            Color background = TraitColor(def.TraitIds.Count > 0 ? def.TraitIds[0] : def.Id);
            string initials = ChampionInitials(def);
            Sprite sprite = Make(key, 48, 48, pixels =>
            {
                FillRounded(pixels, 48, 48, background, 5);
                Border(pixels, 48, 48, PixelUi.CostColor(def.Cost), 3);
                DrawText(pixels, 48, 48, initials, 9, 18, 3, Color.white);
                DrawRole(pixels, 48, 48, def.Role);
            }, new Vector2(0.5f, 0f), 48f);
            return Cache[key] = sprite;
        }

        public static Sprite Creep(CreepDef def)
        {
            string id = def?.Id ?? "creep";
            Sprite real = Real(db => db.CreepSprite(id));
            if (real != null) return real;
            string key = "creep." + id + "." + Localization.Language;
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;
            int size = id.Contains("golem") ? 56 : 48;
            return Cache[key] = Make(key, size, size, pixels =>
            {
                FillCircle(pixels, size, size, new Color(0.48f, 0.34f, 0.20f));
                DrawText(pixels, size, size, Initials(Localization.Get("creep." + id)), 8, size / 2 - 7, 3, Color.white);
            }, new Vector2(0.5f, 0f), 48f);
        }

        public static Sprite Item(ItemDef item)
        {
            if (item == null) return Solid("item.empty", 24, 24, new Color(0, 0, 0, 0), false, "");
            Sprite real = Real(db => db.ItemIcon(item.Id));
            if (real != null) return real;
            string key = "item." + item.Id;
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;
            Color a = ItemColor(string.IsNullOrEmpty(item.RecipeA) ? item.Id : item.RecipeA);
            Color b = ItemColor(string.IsNullOrEmpty(item.RecipeB) ? item.Id : item.RecipeB);
            return Cache[key] = Make(key, 24, 24, pixels =>
            {
                for (int y = 2; y < 22; y++) for (int x = 2; x < 22; x++) pixels[y * 24 + x] = x + y < 24 ? a : b;
                Border(pixels, 24, 24, item.IsComponent ? Color.white : new Color(1f, 0.75f, 0.12f), 2);
                DrawItemSymbol(pixels, 24, item.Id);
            }, new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite Trait(TraitDef trait, int activeTier = 0)
        {
            string id = trait?.Id ?? "trait";
            Sprite real = Real(db => db.TraitIcon(id));
            if (real != null) return real;
            string key = "trait." + id + "." + activeTier + "." + Localization.Language;
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;
            Color medal = activeTier >= 3 ? new Color(1f, 0.76f, 0.12f) : activeTier == 2 ? new Color(0.75f, 0.82f, 0.9f) :
                activeTier == 1 ? new Color(0.72f, 0.42f, 0.20f) : new Color(0.25f, 0.32f, 0.4f);
            Color fill = trait != null && trait.Kind == TraitKind.Origin ? TraitColor(id) : new Color(0.30f, 0.46f, 0.55f);
            return Cache[key] = Make(key, 24, 24, pixels =>
            {
                FillHex(pixels, 24, 24, fill);
                Border(pixels, 24, 24, medal, 2);
                DrawText(pixels, 24, 24, Initials(Localization.Get("trait." + id)).Substring(0, 1), 5, 6, 2, Color.white);
            }, new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite Star(bool gold = false)
        {
            string key = gold ? "star.gold" : "star";
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;
            return Cache[key] = Make(key, 16, 16, pixels =>
            {
                // Sao 13x13 có viền tối + lõi sáng. Bản cũ là các đoạn ngang rời (hai chân là 2 vạch tách khỏi thân),
                // không viền, nên trên sàn cát trông như sao bị rách.
                Color color = gold ? new Color(1f, 0.58f, 0.05f) : new Color(1f, 0.86f, 0.18f);
                Color shine = gold ? new Color(1f, 0.84f, 0.45f) : new Color(1f, 0.97f, 0.7f);
                Color edge = new Color(0.27f, 0.14f, 0.05f);
                string[] rows =
                {
                    "......#......",
                    ".....#y#.....",
                    ".....#h#.....",
                    "....#yhy#....",
                    "#####yhy#####",
                    "#yyyyhhhyyyy#",
                    ".#yyyyhyyyy#.",
                    "..#yyyyyyy#..",
                    "..#yyyyyyy#..",
                    ".#yyyy#yyyy#.",
                    ".#yyy#.#yyy#.",
                    "#yy##...##yy#",
                    "###.......###",
                };
                for (int r = 0; r < rows.Length; r++)
                for (int x = 0; x < rows[r].Length; x++)
                {
                    char c = rows[r][x];
                    if (c == '.') continue;
                    pixels[(14 - r) * 16 + x + 1] = c == '#' ? edge : c == 'h' ? shine : color;
                }
            }, new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Màu của chế độ AI (BrainMode): Giao chiến cam đỏ, Hỗ trợ xanh lá, Rút lui xanh dương.</summary>
        public static Color AiModeColor(int mode) =>
            mode == (int)BrainMode.Support ? new Color(.36f, .86f, .42f) :
            mode == (int)BrainMode.Retreat ? new Color(.42f, .72f, 1f) : new Color(1f, .46f, .24f);

        /// <summary>
        /// Huy hiệu tròn 13x13 cho chế độ AI của một quân: viền tối, vành màu chế độ, lòng tối, icon trắng 7x7
        /// (kiếm / dấu cộng / mũi tên lùi). Thay cho nhãn chữ "Giao chiến" trắng không viền đè lên quân và thanh máu.
        /// </summary>
        public static Sprite AiMode(int mode)
        {
            string key = "aimode." + mode;
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;
            string[] icon = mode == (int)BrainMode.Support
                ? new[] { "..www..", "..www..", "wwwwwww", "wwwwwww", "wwwwwww", "..www..", "..www.." }
                : mode == (int)BrainMode.Retreat
                ? new[] { "...w...", "..ww...", ".wwwwww", "wwwwwww", ".wwwwww", "..ww...", "...w..." }
                : new[] { ".....ww", "....www", "...www.", "w.www..", ".ww....", ".ww....", "w..w..." };
            Color rim = AiModeColor(mode), edge = new Color(.08f, .08f, .12f), fill = new Color(.11f, .13f, .22f);
            return Cache[key] = Make(key, 13, 13, pixels =>
            {
                for (int y = 0; y < 13; y++)
                for (int x = 0; x < 13; x++)
                {
                    float d = Mathf.Sqrt((x - 6) * (x - 6) + (y - 6) * (y - 6));
                    if (d <= 4.6f) pixels[y * 13 + x] = fill;
                    else if (d <= 5.6f) pixels[y * 13 + x] = rim;
                    else if (d <= 6.6f) pixels[y * 13 + x] = edge;
                }
                for (int r = 0; r < 7; r++)
                for (int x = 0; x < 7; x++)
                    if (icon[r][x] == 'w') pixels[(9 - r) * 13 + x + 3] = Color.white;
            }, new Vector2(.5f, .5f), 65f);
        }

        public static Sprite BoardHex(bool player) => Solid(player ? "board.player" : "board.enemy", 48, 56,
            player ? new Color(0.18f, 0.52f, 0.43f) : new Color(0.20f, 0.27f, 0.50f), true, "");

        /// <summary>
        /// Con trỏ ô: viền trắng 2 px + lòng trắng mờ, cùng cỡ ô hex 48×56 (hex_highlight trong Art/Pixel chưa nằm trong
        /// TftDatabase nên đường lui này vẽ trong code). Tô màu bằng SpriteRenderer.color.
        /// </summary>
        public static Sprite HexCursor() => Cursor("cursor.hex", 48, 56, true);

        /// <summary>Con trỏ ô cho hàng chờ (ô vuông bo góc 48×48).</summary>
        public static Sprite SlotCursor() => Cursor("cursor.slot", 48, 48, false);

        private static Sprite Cursor(string key, int w, int h, bool hex)
        {
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;
            return Cache[key] = Make(key, w, h, pixels =>
            {
                bool Inside(int x, int y)
                {
                    if (x < 0 || y < 0 || x >= w || y >= h) return false;
                    if (!hex) return (x >= 3 && x < w - 3) || (y >= 3 && y < h - 3);
                    float nx = Mathf.Abs((x + .5f) / w - .5f) * 2, ny = Mathf.Abs((y + .5f) / h - .5f) * 2;
                    return ny <= .5f || nx + 2 * (ny - .5f) <= 1;
                }
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    if (!Inside(x, y)) continue;
                    bool edge = !Inside(x - 2, y) || !Inside(x + 2, y) || !Inside(x, y - 2) || !Inside(x, y + 2);
                    pixels[y * w + x] = edge ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 70);
                }
            }, new Vector2(0.5f, 0.5f), 48f);
        }

        public static Sprite Bench(int index) => Solid("bench." + index, 48, 48, new Color(0.32f, 0.22f, 0.14f), false, (index + 1).ToString());

        public static Sprite BoardBackground()
        {
            const string key = "board.background";
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;
            return Cache[key] = Make(key, 96, 96, pixels =>
            {
                for (int y = 0; y < 96; y++) for (int x = 0; x < 96; x++)
                {
                    float t = y / 95f;
                    Color baseColor = Color.Lerp(new Color(0.025f, 0.045f, 0.09f), new Color(0.09f, 0.16f, 0.25f), t);
                    bool pattern = ((x + (y / 12) * 6) % 24 == 0) || (y % 12 == 0 && x % 12 < 6);
                    pixels[y * 96 + x] = pattern ? Color.Lerp(baseColor, Color.white, 0.08f) : baseColor;
                }
            }, new Vector2(0.5f, 0.5f), 48f);
        }

        public static Sprite ChampionSprite(string id, Sprite real) => real != null ? real : Champion(TftCatalog.Default.FindChampion(id));
        public static Sprite ItemIcon(string id, Sprite real) => real != null ? real : Item(TftCatalog.Default.FindItem(id));
        public static Sprite TraitIcon(string id, Sprite real, int activeTier = 0) => real != null ? real : Trait(TftCatalog.Default.FindTrait(id), activeTier);
        public static Sprite CreepSprite(string id, Sprite real) => real != null ? real : Creep(TftCatalog.Default.FindCreep(id));

        public static bool ValidateCatalog(out string error)
        {
            var initials = new HashSet<string>();
            foreach (ChampionDef champion in TftCatalog.Default.Champions)
            {
                if (Champion(champion) == null) { error = "Missing champion placeholder: " + champion.Id; return false; }
                string key = champion.Cost + ":" + ChampionInitials(champion);
                if (!initials.Add(key)) { error = "Duplicate champion initials: " + key; return false; }
            }
            foreach (ItemDef item in TftCatalog.Default.Items) if (Item(item) == null) { error = "Missing item placeholder: " + item.Id; return false; }
            foreach (TraitDef trait in TftCatalog.Default.Traits) if (Trait(trait) == null) { error = "Missing trait placeholder: " + trait.Id; return false; }
            error = null;
            return true;
        }

        public static Color TraitColor(string id)
        {
            uint hash = 2166136261;
            foreach (char c in id ?? "") hash = (hash ^ c) * 16777619;
            return OriginColors[hash % OriginColors.Length];
        }

        private static Color ItemColor(string id)
        {
            if (id == "sword") return new Color(0.85f, 0.28f, 0.22f);
            if (id == "bow") return new Color(0.24f, 0.72f, 0.34f);
            if (id == "rod") return new Color(0.64f, 0.30f, 0.84f);
            if (id == "flask") return new Color(0.18f, 0.62f, 0.88f);
            if (id == "vest") return new Color(0.58f, 0.65f, 0.72f);
            return TraitColor(id);
        }

        private static string Initials(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "??";
            string[] words = name.Trim().Split(new[]{' ', '-', '_'}, StringSplitOptions.RemoveEmptyEntries);
            char a = Normalize(words[0][0]);
            char b = Normalize(words.Length > 1 ? words[1][0] : words[0][Math.Min(1, words[0].Length - 1)]);
            return new string(new[]{a, b});
        }

        private static string ChampionInitials(ChampionDef target)
        {
            var used = new HashSet<string>();
            foreach (ChampionDef champion in TftCatalog.Default.Champions)
            {
                if (champion.Cost != target.Cost) continue;
                string name = Localization.Get("champ." + champion.Id);
                string candidate = Initials(name);
                if (used.Contains(candidate))
                {
                    string letters = (name + champion.Id).ToUpperInvariant();
                    char first = candidate[0];
                    for (int i = 1; i < letters.Length; i++)
                    {
                        char second = Normalize(letters[i]);
                        string attempt = new string(new[]{first, second});
                        if (!used.Contains(attempt)) { candidate = attempt; break; }
                    }
                }
                used.Add(candidate);
                if (champion.Id == target.Id) return candidate;
            }
            return Initials(target.Id);
        }

        private static char Normalize(char c)
        {
            string normalized = c.ToString().Normalize(System.Text.NormalizationForm.FormD).ToUpperInvariant();
            char result = normalized[0];
            return Glyphs.ContainsKey(result) ? result : '?';
        }

        private static Sprite Solid(string key, int w, int h, Color fill, bool hex, string text)
        {
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;
            return Cache[key] = Make(key, w, h, pixels =>
            {
                if (hex) FillHex(pixels, w, h, fill); else FillRounded(pixels, w, h, fill, 3);
                Border(pixels, w, h, Color.white * 0.75f, 1);
                if (!string.IsNullOrEmpty(text)) DrawText(pixels, w, h, text, 5, h / 2 - 5, 2, new Color(1,1,1,0.55f));
            }, new Vector2(0.5f, 0.5f), 48f);
        }

        private static Sprite Make(string name, int w, int h, Action<Color32[]> draw, Vector2 pivot, float ppu)
        {
            var pixels = new Color32[w * h];
            draw(pixels);
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels32(pixels); texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), pivot, ppu);
            sprite.name = name; sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static void FillRounded(Color32[] p, int w, int h, Color c, int radius)
        { for (int y=0;y<h;y++) for(int x=0;x<w;x++) if ((x>=radius&&x<w-radius)||(y>=radius&&y<h-radius)) p[y*w+x]=c; }
        private static void FillCircle(Color32[] p, int w, int h, Color c)
        { float r=Mathf.Min(w,h)*0.47f; Vector2 m=new Vector2((w-1)/2f,(h-1)/2f); for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(Vector2.Distance(new Vector2(x,y),m)<=r)p[y*w+x]=c; }
        private static void FillHex(Color32[] p, int w, int h, Color c)
        { for(int y=0;y<h;y++)for(int x=0;x<w;x++){float nx=Mathf.Abs((x+.5f)/w-.5f)*2,ny=Mathf.Abs((y+.5f)/h-.5f)*2;if(ny<=.5f||nx+2*(ny-.5f)<=1)p[y*w+x]=c;} }
        private static void Border(Color32[] p,int w,int h,Color c,int thickness)
        { for(int t=0;t<thickness;t++)for(int x=t;x<w-t;x++){p[t*w+x]=c;p[(h-1-t)*w+x]=c;} for(int y=0;y<h;y++)for(int t=0;t<thickness;t++){p[y*w+t]=c;p[y*w+w-1-t]=c;} }

        private static void DrawText(Color32[] p,int w,int h,string text,int x,int y,int scale,Color c)
        {
            for(int i=0;i<text.Length;i++)
            {
                char ch=char.ToUpperInvariant(text[i]); if(!Glyphs.TryGetValue(ch,out string[] rows)) continue;
                for(int ry=0;ry<rows.Length;ry++)for(int rx=0;rx<5;rx++)if(rows[ry][rx]=='1')
                    for(int sy=0;sy<scale;sy++)for(int sx=0;sx<scale;sx++) Set(p,w,h,x+i*6*scale+rx*scale+sx,y+(4-ry)*scale+sy,c);
            }
        }

        private static void DrawRole(Color32[] p,int w,int h,Role role)
        {
            Color c=new Color(1f,1f,1f,.9f); int ox=w-12,oy=4;
            if(role==Role.Tank) for(int y=0;y<8;y++)for(int x=0;x<8;x++)if(y<6&&x>=y/3&&x<8-y/3)Set(p,w,h,ox+x,oy+y,c);
            else if(role==Role.Ranged) { for(int i=0;i<9;i++)Set(p,w,h,ox+i,oy+i,c); Set(p,w,h,ox+8,oy+6,c); Set(p,w,h,ox+6,oy+8,c); }
            else if(role==Role.Assassin) for(int i=0;i<8;i++){Set(p,w,h,ox+2+i,oy+i,c);Set(p,w,h,ox+3+i,oy+i,c);}
            else { for(int i=1;i<7;i++){Set(p,w,h,ox+4,oy+i,c);Set(p,w,h,ox+i,oy+4,c);} }
        }

        private static void DrawItemSymbol(Color32[] p,int size,string id)
        {
            Color c=Color.white;
            if(id=="sword") for(int i=4;i<19;i++){Set(p,size,size,i,i,c);Set(p,size,size,i,i+1,c);}
            else if(id=="bow") for(int y=4;y<20;y++){int x=5+Mathf.Abs(12-y)/2;Set(p,size,size,x,y,c);Set(p,size,size,17,y,c);}
            else if(id=="rod") { for(int y=4;y<20;y++)Set(p,size,size,12,y,c); FillSmallCircle(p,size,12,18,3,c); }
            else if(id=="flask") { for(int y=5;y<18;y++)for(int x=7;x<17;x++)if(y<9||y>12)Set(p,size,size,x,y,c); }
            else if(id=="vest") { for(int y=5;y<19;y++)for(int x=5;x<19;x++)if(x<9||x>14||y>10)Set(p,size,size,x,y,c); }
            else DrawText(p,size,size,Initials(id).Substring(0,1),7,7,2,c);
        }

        private static void FillSmallCircle(Color32[] p,int w,int cx,int cy,int r,Color c)
        { for(int y=-r;y<=r;y++)for(int x=-r;x<=r;x++)if(x*x+y*y<=r*r)Set(p,w,p.Length/w,cx+x,cy+y,c); }
        private static void Set(Color32[] p,int w,int h,int x,int y,Color c) { if(x>=0&&y>=0&&x<w&&y<h)p[y*w+x]=c; }
    }
}
