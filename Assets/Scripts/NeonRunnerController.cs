using System.Collections.Generic;
using UnityEngine;

namespace NeonSprint
{
    public sealed class NeonRunnerController : MonoBehaviour
    {
        public float laneChangeSpeed=12f, gravity=25f, jumpVelocity=10.5f;
        static readonly float[] lanes={-2.9f,0f,2.9f};
        public int Lane { get; private set; }=1;
        public bool Grounded=>transform.position.y<=0.02f;
        Transform model,body,head,leftLeg,rightLeg,leftArm,rightArm,cap,beanie,board;
        readonly List<GameObject> hair=new List<GameObject>();
        Material outfit,skin,hairMat,shoe,hat;
        float targetX,vy,clock,slideRemaining;
        Renderer[] modelRenderers;
        bool damageFlash;
        NeonAudioManager audioManager;
        public bool IsSliding => slideRemaining > 0f;
        static Color C(string h){Color c;ColorUtility.TryParseHtmlString(h,out c);return c;}
        Material Mat(string h){var m=new Material(Shader.Find("Standard"));m.color=C(h);return m;}
        GameObject Part(string n,PrimitiveType p,Transform parent,Vector3 pos,Vector3 scale,Material mat)
        {
            var g=GameObject.CreatePrimitive(p);g.name=n;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;
            var r=g.GetComponent<Renderer>();if(r)r.sharedMaterial=mat;var c=g.GetComponent<Collider>();if(c)Destroy(c);return g;
        }
        void Awake()
        {
            audioManager = FindObjectOfType<NeonAudioManager>();
            model=new GameObject("RunnerVisual").transform;model.SetParent(transform,false);
            outfit=Mat("#dce8e3");skin=Mat("#c99570");hairMat=Mat("#342820");shoe=Mat("#85bca9");hat=Mat("#85bca9");
            body=Part("Body",PrimitiveType.Capsule,model,new Vector3(0,1.02f,0),new Vector3(.58f,.78f,.58f),outfit).transform;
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
            foreach(string style in new[]{"short","long","curly"})
            {var h=Part("Hair_"+style,PrimitiveType.Sphere,model,new Vector3(0,1.9f,0),new Vector3(.46f,.22f,.46f),hairMat);hair.Add(h);h.SetActive(style=="short");}
            modelRenderers=model.GetComponentsInChildren<Renderer>(true);
        }
        public void ApplyAppearance(RunnerAppearance a)
        {
            if(a==null)return;
            outfit.color=C(a.character=="character_sage"?"#cdd9c8":a.character=="character_dusk"?"#dfd0c8":"#dce8e3");
            if(a.jacket=="jacket_tide")outfit.color=C("#829e9d");
            if(a.jacket=="jacket_clay")outfit.color=C("#b48f84");
            if(a.jacket=="daily_jacket")outfit.color=C("#d5b89b");
            skin.color=C(a.face=="light"?"#e8c9aa":a.face=="warm"?"#a96f51":a.face=="deep"?"#704735":"#c99570");
            shoe.color=C(a.shoes=="shoes_mint"?"#91b9a2":a.shoes=="shoes_amber"?"#c7a969":a.shoes=="daily_shoes"?"#e0d6c2":"#85bca9");
            cap.gameObject.SetActive(a.hat=="hat_cap"||a.hat=="daily_cap"||a.hat=="hat_park");
            beanie.gameObject.SetActive(a.hat=="hat_beanie");
            board.gameObject.SetActive(a.board=="board_moon");
            string[] styles={"short","long","curly"};for(int i=0;i<hair.Count;i++)hair[i].SetActive(a.hair==styles[i]);
        }
        public void SetDamageFlash(bool active)
        {
            if(damageFlash==active)return;
            damageFlash=active;
            if(!active&&modelRenderers!=null)foreach(Renderer r in modelRenderers)if(r)r.enabled=true;
        }
        public void ResetToCenter()
        {
            SetDamageFlash(false);
            Lane = 1;
            targetX = 0f;
            var p = transform.position;
            p.x = 0f;
            p.y = 0f;
            transform.position = p;
            vy = 0f;
            slideRemaining = 0f;
            if (model) model.localScale = Vector3.one;
        }
        public void MoveLane(int direction){Lane=Mathf.Clamp(Lane+direction,0,2);targetX=lanes[Lane];}
        public void Jump(){if(Grounded){slideRemaining=0f;vy=jumpVelocity;if(!audioManager)audioManager=FindObjectOfType<NeonAudioManager>();if(audioManager)audioManager.Play("jump");}}
        public void BoostJump(){if(Grounded){slideRemaining=0f;vy=jumpVelocity*1.57f;if(!audioManager)audioManager=FindObjectOfType<NeonAudioManager>();if(audioManager)audioManager.Play("jump");}}
        public void Slide(){if(Grounded&&slideRemaining<=0f)slideRemaining=.72f;}
        public void Tick(float dt,bool running)
        {
            clock+=dt;
            if(damageFlash&&modelRenderers!=null){bool visible=(Mathf.FloorToInt(Time.time*12f)%2)==0;foreach(Renderer r in modelRenderers)if(r)r.enabled=visible;}
            if(running&&slideRemaining>0f)slideRemaining=Mathf.Max(0f,slideRemaining-dt);if(model)model.localScale=Vector3.Lerp(model.localScale,IsSliding?new Vector3(1f,.56f,1f):Vector3.one,1f-Mathf.Exp(-18f*dt));var p=transform.position;p.x=Mathf.Lerp(p.x,targetX,1-Mathf.Exp(-laneChangeSpeed*dt));
            if(running){p.y+=vy*dt;vy-=gravity*dt;if(p.y<0){p.y=0;vy=0;}}
            transform.position=p;
            float swing=running?Mathf.Sin(clock*13f):Mathf.Sin(clock*2f)*.04f;
            if(body) { Vector3 bp=body.localPosition; bp.y=1.02f+(running&&!IsSliding?Mathf.Abs(Mathf.Sin(clock*13f))*.055f:0f); body.localPosition=bp; body.localRotation=Quaternion.Euler(running&&!IsSliding?Mathf.Sin(clock*13f)*3f:0f,0f,running?Mathf.Sin(clock*6.5f)*2f:0f); }
            if(head) head.localRotation=Quaternion.Euler(running?Mathf.Sin(clock*13f)*2f:0f,Mathf.Sin(clock*1.7f)*1.5f,0f);
            leftLeg.localRotation=Quaternion.Euler(swing*38,0,0);rightLeg.localRotation=Quaternion.Euler(-swing*38,0,0);
            leftArm.localRotation=Quaternion.Euler(-swing*22,0,0);rightArm.localRotation=Quaternion.Euler(swing*22,0,0);
        }
    }
}
