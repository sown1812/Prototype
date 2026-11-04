using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>Scenery assembled from replaceable tiles and props, anchored to the board.</summary>
    public sealed class TftScenery : MonoBehaviour
    {
        private SpriteRenderer _ground;
        /// <summary>Màu cỏ chiếm đa số ở mép trên/dưới của board/arena_bg (đo trên ảnh).</summary>
        private static readonly Color ArenaEdge = new Color32(46, 90, 52, 255);
        private static Sprite Piece(string name) => Resources.Load<Sprite>("TftScenery/" + name);

        public static TftScenery Create(Transform parent, HexLayout layout)
        {
            var root=new GameObject("ArenaComponents");root.transform.SetParent(parent,false);
            var scene=root.AddComponent<TftScenery>();
            Sprite arenaBg = TftArt.Ui("arena_bg");
            if (arenaBg != null)
            {
                // arena_bg vẽ sẵn sàn đá, gờ hàng chờ và ranh giới hai nửa sân theo đúng HexLayout
                // (Tools/Art/pixelgen/ui.py: tâm ảnh = gốc thế giới). Phải đứng yên ở (0, 0): bản cũ đặt
                // x = 1.6 và cho y chạy theo camera (camera dời theo HUD) nên sàn trượt khỏi lưới ô.
                scene._ground = scene.Add("Terrain/ArenaBg", "", Vector2.zero, -25);
                scene._ground.sprite = arenaBg;
                scene._ground.drawMode = SpriteDrawMode.Simple;
                return scene;
            }

            scene._ground=scene.Add("Terrain/Grass","grass",Vector2.zero,-20);
            scene._ground.drawMode=SpriteDrawMode.Tiled; scene._ground.size=new Vector2(40,30);
            Vector3 start=layout.CellToWorld(new Game.Logic.Tft.Cell(0,0));
            float bottom=layout.BenchToWorld(0).y-.65f, top=start.y+7*HexLayout.RowSpacing+.75f;
            Vector2 center=new Vector2(start.x+3.25f,(top+bottom)*.5f);
            var floor=scene.Add("Platform/StoneTiles","stone",center,-10);
            floor.drawMode=SpriteDrawMode.Tiled;floor.size=new Vector2(9.4f,top-bottom);
            for(int side=-1;side<=1;side+=2)
            {
                float x=center.x+side*4.9f;
                scene.Add("Torches/Top"+side,"torch",new Vector2(x,top+.1f),-5);
                scene.Add("Torches/Bottom"+side,"torch",new Vector2(x,bottom+.4f),-5);
                scene.Add("Flags/"+side,side<0?"flag_blue":"flag_red",new Vector2(x+side*.7f,center.y),-6);
                for(int i=0;i<3;i++)scene.Add("Trees/"+side+"_"+i,"tree",new Vector2(x+side*(1.4f+i%2),bottom+1+i*3),-7);
            }
            scene.Add("Props/Crate","crate",new Vector2(center.x+5.6f,bottom+1),-5);
            scene.Add("Props/Barrel","barrel",new Vector2(center.x+6.1f,bottom+.8f),-5);
            scene.Add("Props/Bush","bush",new Vector2(center.x-5.8f,bottom+2.7f),-5);
            scene.Add("Props/Rock","rock",new Vector2(center.x+6f,top-1.8f),-5);
            return scene;
        }

        private void LateUpdate()
        {
            Camera camera=Camera.main;
            if(camera==null||_ground==null)return;
            Sprite arenaBg = TftArt.Ui("arena_bg");
            if (arenaBg != null)
            {
                // Đứng yên (xem Create). Màn cao hơn 16:9 (4:3 máy tính bảng) cho camera nhìn vượt mép ảnh: tô nền camera
                // đúng màu cỏ ở mép arena_bg để phần dư liền với cảnh thay vì một dải đen.
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = ArenaEdge;
                return;
            }
            _ground.transform.position=new Vector3(camera.transform.position.x,camera.transform.position.y,0);
            _ground.size=new Vector2(camera.orthographicSize*2*camera.aspect+4,camera.orthographicSize*2+4);
        }

        private SpriteRenderer Add(string name,string sprite,Vector2 position,int order)
        {
            string[] parts=name.Split('/');Transform parent=transform;
            for(int i=0;i<parts.Length-1;i++)
            {
                Transform group=parent.Find(parts[i]);
                if(group==null){group=new GameObject(parts[i]).transform;group.SetParent(parent,false);}
                parent=group;
            }
            var go=new GameObject(parts[parts.Length-1],typeof(SpriteRenderer));go.transform.SetParent(parent,false);go.transform.position=position;
            var renderer=go.GetComponent<SpriteRenderer>();renderer.sprite=Piece(sprite);renderer.sortingOrder=order;return renderer;
        }
        private void Strip(string name,Vector2 position,Vector2 size,Color color,int order)
        {
            var renderer=Add(name,"",position,order);renderer.sprite=CombatPlayer.WhiteSprite;renderer.color=color;
            renderer.transform.localScale=new Vector3(size.x,size.y,1);
        }

        public static void BuildMenu(Transform parent)
        {
            var root=Ui.Rect("MenuSceneryComponents",parent);root.Stretch();
            Ui.Image("Sky",root,new Color(.12f,.15f,.25f)).rectTransform.Stretch();
            // Thiếu sprite thì Image không sprite tô NGUYÊN Ô TRẮNG: nền menu từng ra một dải trắng dưới đáy
            // và mấy khối trắng to ở chỗ lâu đài/mây/cây. Không có art thì dùng màu cỏ trầm, không dùng trắng.
            Sprite grass=Piece("grass");
            var ground=Ui.Image("GroundTiles",root,grass!=null?Color.white:new Color(.17f,.29f,.18f),grass);
            if(grass!=null)ground.type=Image.Type.Tiled;
            ground.rectTransform.anchorMin=Vector2.zero;ground.rectTransform.anchorMax=new Vector2(1,.36f);ground.rectTransform.offsetMin=ground.rectTransform.offsetMax=Vector2.zero;
            MenuProp(root,"Castle","castle",.77f,.46f,430);
            MenuProp(root,"CloudA","cloud",.58f,.76f,240);MenuProp(root,"CloudB","cloud",.88f,.84f,180);
            MenuProp(root,"TreeA","tree",.57f,.25f,310);MenuProp(root,"TreeB","tree",.95f,.25f,360);
            MenuProp(root,"FlagA","flag_blue",.69f,.2f,190);MenuProp(root,"FlagB","flag_red",.85f,.19f,190);
        }
        private static void MenuProp(Transform parent,string name,string sprite,float x,float y,float size)
        {
            Sprite art=Piece(sprite);
            if(art==null)return; // thà trống còn hơn một ô trắng to bằng cả cái lâu đài
            var image=Ui.Image(name,parent,Color.white,art);image.preserveAspect=true;image.raycastTarget=false;
            image.rectTransform.Place(x,y,Vector2.zero,new Vector2(size,size));
        }
    }
}
