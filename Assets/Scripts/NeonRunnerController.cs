using System.Collections.Generic;
using UnityEngine;

namespace NeonSprint
{
    public sealed class NeonRunnerController : MonoBehaviour
    {
        public float laneChangeSpeed=12f, gravity=25f, jumpVelocity=10.5f;
        public NeonTrackController track;
        [Header("Hair motion")]
        [Range(0f,2f)] public float hairWindStrength=.35f;
        [Range(1f,18f)] public float hairSpring=8f;
        const int LaneCount = 5;
        public int Lane { get; private set; }=2;
        public bool Grounded=>verticalOffset<=0.02f;
        Transform model,leftLeg,rightLeg,leftArm,rightArm,cap,beanie,board,head,hairRoot,clothHemL,clothHemR;
        readonly List<GameObject> hairParts=new List<GameObject>();
        readonly List<Transform> hairTips=new List<Transform>();
        readonly List<Vector3> hairRestPositions=new List<Vector3>();
        readonly List<Vector3> hairVelocities=new List<Vector3>();
        Vector3 hemRestL,hemRestR,hemVelocityL,hemVelocityR;
        bool isRunning;
        Material outfit,skin,hairMat,shoe,hat;
        float targetX,vy,clock,verticalOffset,windPhase;
        bool nextJumpBoost,flightMode;
        static Color C(string h){Color c;ColorUtility.TryParseHtmlString(h,out c);return c;}
        Material Mat(string h)
        {
            Material keep = Resources.Load<Material>("Keep");
            Shader shader = keep != null ? keep.shader : null;
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("[NeonRunner] No included shader is available; runner visuals are disabled safely.");
                return null;
            }
            var material = new Material(shader);
            material.color = C(h);
            return material;
        }
        Texture2D CreateFabricTexture(bool normalMap)
        {
            const int size=128;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);
            tex.name=normalMap?"Neon_Fabric_Normal":"Neon_Fabric_Woven";
            tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Bilinear;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float u=x/(float)size,v=y/(float)size;
                float warp=Mathf.Pow(Mathf.Clamp01(.5f+.5f*Mathf.Cos(u*size*.78f)),5f);
                float weft=Mathf.Pow(Mathf.Clamp01(.5f+.5f*Mathf.Cos(v*size*.78f)),5f);
                float grain=(warp+weft)*.12f+Mathf.PerlinNoise(u*48f,v*48f)*.08f;
                if(normalMap)
                {
                    float nx=Mathf.Sin(u*size*.78f)*.10f,ny=Mathf.Sin(v*size*.78f)*.10f;
                    Vector3 n=new Vector3(-nx,-ny,1f).normalized;
                    tex.SetPixel(x,y,new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f,1f));
                }
                else
                {
                    float shade=.88f+grain;
                    tex.SetPixel(x,y,new Color(shade,shade,shade,1f));
                }
            }
            tex.Apply(false,true);return tex;
        }
        void ConfigureFabric(Material material)
        {
            if(!material)return;
            material.name="Neon_Woven_Clothing";
            material.mainTexture=CreateFabricTexture(false);
            material.mainTextureScale=new Vector2(2.4f,2.4f);
            if(material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap",CreateFabricTexture(true));
                material.SetFloat("_BumpScale",.32f);
                material.EnableKeyword("_NORMALMAP");
            }
            if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",.22f);
            if(material.HasProperty("_Metallic"))material.SetFloat("_Metallic",.02f);
        }
        Texture2D CreateHairStrandTexture()
        {
            const int size=128;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);
            tex.name="Neon_Procedural_Hair_Strands";
            tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Bilinear;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float u=x/(float)size,v=y/(float)size;
                float strand=Mathf.Pow(Mathf.Clamp01(.5f+.5f*Mathf.Sin(u*size*.72f+Mathf.Sin(v*18f+u*7f)*1.8f)),9f);
                float noise=Mathf.PerlinNoise(u*34f,v*5f)*.22f;
                float shade=Mathf.Clamp01(.48f+strand*.34f+noise);
                tex.SetPixel(x,y,new Color(shade,shade,shade,1f));
            }
            tex.Apply(false,true);return tex;
        }
        GameObject Part(string n,PrimitiveType p,Transform parent,Vector3 pos,Vector3 scale,Material mat)
        {
            var g=GameObject.CreatePrimitive(p);g.name=n;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;
            var r=g.GetComponent<Renderer>();if(r)r.sharedMaterial=mat;var c=g.GetComponent<Collider>();if(c)Destroy(c);return g;
        }
        void Awake()
        {
            model=new GameObject("RunnerVisual").transform;model.SetParent(transform,false);
            outfit=Mat("#dce8e3");skin=Mat("#c99570");hairMat=Mat("#342820");shoe=Mat("#85bca9");hat=Mat("#85bca9");
            if(!outfit||!skin||!hairMat||!shoe||!hat)
            {
                Debug.LogError("[NeonRunner] Required materials are unavailable. Runner visuals disabled to prevent startup exceptions.");
                enabled=false;
                return;
            }
            ConfigureFabric(outfit);
            hairMat.mainTexture=CreateHairStrandTexture();
            hairMat.SetFloat("_Glossiness",.38f);
            Part("Body",PrimitiveType.Capsule,model,new Vector3(0,1.02f,0),new Vector3(.58f,.78f,.58f),outfit);
            clothHemL=Part("JacketHemL",PrimitiveType.Cube,model,new Vector3(-.19f,.66f,-.17f),new Vector3(.20f,.30f,.08f),outfit).transform;
            clothHemR=Part("JacketHemR",PrimitiveType.Cube,model,new Vector3(.19f,.66f,-.17f),new Vector3(.20f,.30f,.08f),outfit).transform;
            hemRestL=clothHemL.localPosition;hemRestR=clothHemR.localPosition;
            head=Part("Head",PrimitiveType.Sphere,model,new Vector3(0,1.68f,0),new Vector3(.5f,.58f,.48f),skin).transform;
            Part("EyeL",PrimitiveType.Sphere,model,new Vector3(-.09f,1.7f,.22f),Vector3.one*.045f,hairMat);
            Part("EyeR",PrimitiveType.Sphere,model,new Vector3(.09f,1.7f,.22f),Vector3.one*.045f,hairMat);
            leftArm=Part("ArmL",PrimitiveType.Capsule,model,new Vector3(-.38f,1.02f,0),new Vector3(.18f,.6f,.18f),outfit).transform;
            rightArm=Part("ArmR",PrimitiveType.Capsule,model,new Vector3(.38f,1.02f,0),new Vector3(.18f,.6f,.18f),outfit).transform;
            leftLeg=Part("LegL",PrimitiveType.Capsule,model,new Vector3(-.16f,.4f,0),new Vector3(.24f,.7f,.24f),hairMat).transform;
            rightLeg=Part("LegR",PrimitiveType.Capsule,model,new Vector3(.16f,.4f,0),new Vector3(.24f,.7f,.24f),hairMat).transform;
            Part("ShoeL",PrimitiveType.Cube,model,new Vector3(-.16f,.15f,.07f),new Vector3(.25f,.12f,.36f),shoe);
            Part("ShoeR",PrimitiveType.Cube,model,new Vector3(.16f,.15f,.07f),new Vector3(.25f,.12f,.36f),shoe);
            cap=new GameObject("Cap").transform;cap.SetParent(model,false);
            Part("Cap",PrimitiveType.Cylinder,cap,new Vector3(0,2f,0),new Vector3(.35f,.16f,.35f),hat);
            beanie=new GameObject("Beanie").transform;beanie.SetParent(model,false);
            Part("Beanie",PrimitiveType.Sphere,beanie,new Vector3(0,1.98f,0),new Vector3(.45f,.25f,.45f),hat);
            board=new GameObject("Board").transform;board.SetParent(model,false);
            Part("Deck",PrimitiveType.Cube,board,new Vector3(0,.08f,0),new Vector3(.65f,.1f,1.15f),Mat("#a89bb8"));
            cap.gameObject.SetActive(false);beanie.gameObject.SetActive(false);board.gameObject.SetActive(false);
            BuildHair("short");
        }
        void ClearHair()
        {
            foreach(var p in hairParts)if(p)Destroy(p);
            hairParts.Clear();hairTips.Clear();hairRestPositions.Clear();hairVelocities.Clear();
            if(hairRoot)Destroy(hairRoot.gameObject);
        }
        GameObject HairPart(string name,PrimitiveType type,Transform parent,Vector3 pos,Vector3 scale)
        {
            var g=Part(name,type,parent,pos,scale,hairMat);hairParts.Add(g);return g;
        }
        void AddHairTip(Transform t){hairTips.Add(t);hairRestPositions.Add(t.localPosition);hairVelocities.Add(Vector3.zero);}
        void BuildHair(string style)
        {
            ClearHair();hairRoot=new GameObject("HairStyle_"+style).transform;hairRoot.SetParent(head,false);hairRoot.localPosition=Vector3.zero;
            // All styles are built around the same head anchor; geometry is lightweight and collider-free.
            HairPart("HairCap",PrimitiveType.Sphere,hairRoot,new Vector3(0,.19f,-.015f),new Vector3(.51f,.30f,.49f));
            switch(style)
            {
                case "long":
                case "long_wavy":
                    HairPart("BackLength",PrimitiveType.Capsule,hairRoot,new Vector3(0,-.16f,-.19f),new Vector3(.40f,.72f,.25f));
                    HairPart("SideL",PrimitiveType.Capsule,hairRoot,new Vector3(-.22f,-.13f,.015f),new Vector3(.15f,.67f,.17f));
                    HairPart("SideR",PrimitiveType.Capsule,hairRoot,new Vector3(.22f,-.13f,.015f),new Vector3(.15f,.67f,.17f));
                    if(style=="long_wavy")for(int i=0;i<4;i++)HairPart("Wave"+i,PrimitiveType.Sphere,hairRoot,new Vector3((i%2==0?-.18f:.18f),-.25f-(i/2)*.2f,-.18f),new Vector3(.12f,.22f,.13f));
                    break;
                case "ponytail":
                    HairPart("PonyBase",PrimitiveType.Sphere,hairRoot,new Vector3(0,.03f,-.24f),new Vector3(.22f,.2f,.2f));
                    var pony=HairPart("PonyTail",PrimitiveType.Capsule,hairRoot,new Vector3(0,-.35f,-.37f),new Vector3(.17f,.55f,.17f)).transform;AddHairTip(pony);
                    break;
                case "bun":
                    HairPart("Bun",PrimitiveType.Sphere,hairRoot,new Vector3(0,.18f,-.3f),new Vector3(.25f,.24f,.24f));
                    break;
                case "braids":
                    for(int side=-1;side<=1;side+=2){var braid=HairPart("Braid",PrimitiveType.Capsule,hairRoot,new Vector3(side*.25f,-.32f,-.04f),new Vector3(.12f,.55f,.13f)).transform;AddHairTip(braid);}
                    break;
                case "bob":
                    HairPart("BobBack",PrimitiveType.Sphere,hairRoot,new Vector3(0,-.08f,-.17f),new Vector3(.48f,.43f,.31f));
                    HairPart("BobFringe",PrimitiveType.Sphere,hairRoot,new Vector3(0,.10f,.20f),new Vector3(.44f,.20f,.15f));
                    break;
                case "afro":
                    HairPart("AfroVolume",PrimitiveType.Sphere,hairRoot,new Vector3(0,.16f,-.01f),new Vector3(.62f,.47f,.58f));
                    break;
                case "undercut":
                    HairPart("TopSweep",PrimitiveType.Sphere,hairRoot,new Vector3(0,.23f,.03f),new Vector3(.48f,.19f,.42f));
                    break;
                case "curly":
                    for(int i=0;i<9;i++){float a=i*Mathf.PI*2/9f;HairPart("Curl"+i,PrimitiveType.Sphere,hairRoot,new Vector3(Mathf.Cos(a)*.22f,.18f,Mathf.Sin(a)*.2f),Vector3.one*.19f);}
                    break;
                case "crew_cut":
                case "fade":
                case "quiff":
                case "slick_back":
                    HairPart("MensTop",PrimitiveType.Sphere,hairRoot,new Vector3(0,.25f,-.01f),new Vector3(.47f,.20f,.43f));
                    if(style=="quiff")HairPart("Quiff",PrimitiveType.Sphere,hairRoot,new Vector3(0,.31f,.16f),new Vector3(.31f,.18f,.22f));
                    if(style=="slick_back")HairPart("SlickBack",PrimitiveType.Sphere,hairRoot,new Vector3(0,.18f,-.17f),new Vector3(.42f,.17f,.28f));
                    break;
                case "pixie":
                    HairPart("PixieTop",PrimitiveType.Sphere,hairRoot,new Vector3(0,.22f,.01f),new Vector3(.48f,.25f,.43f));
                    break;
                case "layered":
                    HairPart("LayerBack",PrimitiveType.Capsule,hairRoot,new Vector3(0,-.12f,-.18f),new Vector3(.42f,.58f,.25f));
                    HairPart("LayerFringe",PrimitiveType.Sphere,hairRoot,new Vector3(0,.10f,.19f),new Vector3(.42f,.18f,.14f));
                    break;
                case "twin_tails":
                    for(int side=-1;side<=1;side+=2){var tail=HairPart("TwinTail",PrimitiveType.Capsule,hairRoot,new Vector3(side*.29f,-.30f,-.16f),new Vector3(.14f,.50f,.14f)).transform;AddHairTip(tail);}
                    break;
                default: // short textured cut
                    for(int i=0;i<5;i++)HairPart("Texture"+i,PrimitiveType.Sphere,hairRoot,new Vector3((i-2)*.13f,.28f,-.02f),new Vector3(.16f,.15f,.18f));
                    HairPart("Fringe",PrimitiveType.Sphere,hairRoot,new Vector3(0,.10f,.2f),new Vector3(.36f,.13f,.12f));
                    break;
            }
        }
        public void ApplyAppearance(RunnerAppearance a)
        {
            if(a==null||!outfit||!skin||!shoe||!hat||!hairMat||!cap||!beanie||!board)return;
            outfit.color=C(a.character=="character_sage"?"#cdd9c8":a.character=="character_dusk"?"#dfd0c8":"#dce8e3");
            if(a.jacket=="jacket_tide")outfit.color=C("#829e9d");
            if(a.jacket=="jacket_clay")outfit.color=C("#b48f84");
            skin.color=C(a.face=="light"?"#e8c9aa":a.face=="warm"?"#a96f51":a.face=="deep"?"#704735":"#c99570");
            shoe.color=C(a.shoes=="shoes_mint"?"#91b9a2":a.shoes=="shoes_amber"?"#c7a969":"#85bca9");
            cap.gameObject.SetActive(a.hat=="hat_cap"||a.hat=="daily_cap");
            beanie.gameObject.SetActive(a.hat=="hat_beanie");
            board.gameObject.SetActive(a.board=="board_moon");
            hairMat.color=C(a.hairColor=="blonde"?"#d9b66f":a.hairColor=="auburn"?"#87452f":a.hairColor=="black"?"#17191d":a.hairColor=="silver"?"#aaaeb8":a.hairColor=="blue"?"#426b9b":a.hairColor=="pink"?"#bd7897":"#342820");
            BuildHair(a.hair);
        }
        void LateUpdate()
        {
            SimulateClothing();
            if(hairTips.Count==0||hairRoot==null)return;
            float dt=Mathf.Min(Time.deltaTime,.04f);
            if(dt<=0f)return;
            Vector3 wind=new Vector3(Mathf.Sin(Time.time*1.7f)*hairWindStrength*.65f,-.18f,Mathf.Cos(Time.time*1.3f)*hairWindStrength);
            for(int i=0;i<hairTips.Count;i++)
            {
                var t=hairTips[i];if(!t)continue;
                Vector3 rest=hairRestPositions[i];
                Vector3 displacement=t.localPosition-rest;
                Vector3 acceleration=(-displacement*hairSpring)+wind;
                acceleration.y-=1.15f;
                Vector3 velocity=hairVelocities[i]+acceleration*dt;
                velocity*=Mathf.Exp(-2.8f*dt);
                Vector3 next=t.localPosition+velocity*dt;
                Vector3 offset=next-rest;
                if(offset.magnitude>.24f)next=rest+offset.normalized*.24f;
                hairVelocities[i]=velocity;
                t.localPosition=next;
                t.localRotation=Quaternion.Slerp(t.localRotation,Quaternion.Euler(velocity.z*18f,0f,-velocity.x*18f),1f-Mathf.Exp(-hairSpring*dt));
            }
        }
        void SimulateClothing()
        {
            if(!clothHemL||!clothHemR)return;
            float dt=Mathf.Min(Time.deltaTime,.04f);
            if(dt<=0f)return;
            float runFactor=isRunning?1f:.18f;
            Vector3 wind=new Vector3(Mathf.Sin(Time.time*1.8f)*.10f,-.10f,(-.20f-Mathf.Abs(Mathf.Sin(clock*13f))*.22f)*runFactor);
            hemVelocityL+=((- (clothHemL.localPosition-hemRestL)*12f)+wind)*dt;
            hemVelocityR+=((- (clothHemR.localPosition-hemRestR)*12f)+wind)*dt;
            hemVelocityL*=Mathf.Exp(-4.2f*dt);hemVelocityR*=Mathf.Exp(-4.2f*dt);
            clothHemL.localPosition+=hemVelocityL*dt;clothHemR.localPosition+=hemVelocityR*dt;
            clothHemL.localRotation=Quaternion.Euler(hemVelocityL.z*24f,0f,-hemVelocityL.x*18f);
            clothHemR.localRotation=Quaternion.Euler(hemVelocityR.z*24f,0f,-hemVelocityR.x*18f);
        }
        public void ResetToCenter()
        {
            Lane=LaneCount/2;targetX=0f;verticalOffset=0f;var p=transform.position;
            p.x=track?track.CenterAt(3f):0f;p.y=track?track.HeightAt(3f):0f;transform.position=p;
            vy=0f;nextJumpBoost=false;flightMode=false;
        }
        public void MoveLane(int direction)
        {
            if(direction==0)return;
            int count=track?track.LaneCount:LaneCount;
            Lane=Mathf.Clamp(Lane+direction,0,count-1);
            targetX=track?track.LaneOffset(Lane):(Lane-(count-1)*.5f)*1.65f;
        }
        public void EnableNextLongJump(){nextJumpBoost=true;}
        public void SetFlightMode(bool active)
        {
            if (flightMode == active) return;
            flightMode = active;
            if (active) vy = 0f;
            else if (verticalOffset > 0.02f) vy = -1f;
        }
        public void Jump(){if(!Grounded)return;vy=jumpVelocity*(nextJumpBoost?1.75f:1f);nextJumpBoost=false;}
        public void Tick(float dt,bool running)
        {
            // GameManager calls Tick directly. If startup intentionally disabled the
            // visual rig because a required shader/material is missing, never touch
            // uninitialized limb transforms here.
            if (!leftLeg || !rightLeg || !leftArm || !rightArm)
                return;

            isRunning=running;clock+=dt;windPhase+=dt;var p=transform.position;float roadCenter=track?track.CenterAt(3f):0f;
            if(track) targetX=track.LaneOffset(Lane);
            float laneOffset=Mathf.Lerp(p.x-roadCenter,targetX,1-Mathf.Exp(-laneChangeSpeed*dt));
            float roadLimit=track?track.roadWidth*.43f:3.5f;
            p.x=roadCenter+Mathf.Clamp(laneOffset,-roadLimit,roadLimit);
            if(running){if(flightMode){verticalOffset=Mathf.Lerp(verticalOffset,3.1f,1f-Mathf.Exp(-3.5f*dt));vy=0f;}else{verticalOffset+=vy*dt;vy-=gravity*dt;if(verticalOffset<0){verticalOffset=0;vy=0;}}
                p.y=(track?track.HeightAt(3f):0f)+verticalOffset;}
            transform.position=p;
            float swing=running?Mathf.Sin(clock*13f):Mathf.Sin(clock*2f)*.04f;
            leftLeg.localRotation=Quaternion.Euler(swing*38,0,0);rightLeg.localRotation=Quaternion.Euler(-swing*38,0,0);
            leftArm.localRotation=Quaternion.Euler(-swing*22,0,0);rightArm.localRotation=Quaternion.Euler(swing*22,0,0);
        }
    }
}