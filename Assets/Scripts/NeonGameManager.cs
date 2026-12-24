using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSprint
{
    public sealed class NeonGameManager : MonoBehaviour
    {
        public enum State { Menu, Running, Paused, Over }
        public event Action<int,int,int> HudChanged;
        public event Action<State> StateChanged;
        public NeonRunnerController runner;
        public NeonCosmeticStore store;
        public float startSpeed=16f,maxSpeed=35f;
        public int startingLives=3;
        class Item { public GameObject go;public string kind;public bool used; }
        readonly List<Item> items=new List<Item>();
        readonly float[] lane={-2.9f,0,2.9f};
        State state=State.Menu;
        public State CurrentState => state;
        public int Score => Mathf.FloorToInt(score);
        public int Gems => gems;
        public int Lives => lives;
        public int Level => level;
        public int Best => best;
        public int JumpBoosts => runner ? runner.JumpBoosts : 0;
        public bool IsRunning => state == State.Running;
        public bool CanStartRun => state == State.Menu || state == State.Over;
        float score,elapsed,speed,spawn,invulnerable;
        int lives,gems,level=1,best;
        void Awake(){if(!runner)runner=FindAnyObjectByType<NeonRunnerController>();if(!store)store=FindObjectOfType<NeonCosmeticStore>();best=PlayerPrefs.GetInt("neon-sprint-3d-best",0);}
        void Start(){if(runner&&store)runner.ApplyAppearance(store.Appearance);}
        public void StartRun()
        {
            Clear();score=elapsed=0;gems=0;level=1;lives=startingLives;speed=startSpeed;spawn=1.1f;invulnerable=0;
            if(runner){runner.transform.position=new Vector3(0,0,3);runner.ResetToCenter();}
            SetState(State.Running);Publish();
        }
        public void Pause(){if(state==State.Running)SetState(State.Paused);}
        public void Resume(){if(state==State.Paused)SetState(State.Running);}
        void Update()
        {
            float dt=Mathf.Min(Time.deltaTime,.04f);
            if(state!=State.Running){if(runner)runner.Tick(dt,false);return;}
            elapsed+=dt;invulnerable=Mathf.Max(0,invulnerable-dt);speed=Mathf.Min(maxSpeed,startSpeed+elapsed*.22f);
            score+=dt*speed*1.35f;int next=Mathf.FloorToInt(score/1200)+1;
            if(next>level){level=next;if(store)store.UpdateHighestLevel(level);}
            if(runner)runner.Tick(dt,true);
            spawn-=dt;if(spawn<=0){SpawnPattern();spawn=Mathf.Max(.95f,1.55f-elapsed*.007f)+UnityEngine.Random.Range(0,.48f);}
            TickItems(dt);Publish();
        }
        void SpawnPattern()
        {
            int patternIndex=Mathf.FloorToInt(elapsed/1.75f);
            int blocked=patternIndex==0?0:patternIndex==1?2:UnityEngine.Random.Range(0,3);
            string obstacle=patternIndex==0?"block":patternIndex==1?"barrier":(UnityEngine.Random.value>.5f?"block":"barrier");
            float z=-62;Spawn(obstacle,lane[blocked],z,obstacle=="block"?.7f:.55f);
            if(UnityEngine.Random.value>.22f)
            {
                int gemLane=(blocked+1+UnityEngine.Random.Range(0,2))%3;
                Spawn("gem",lane[gemLane],z-1f,1.15f);
                if(UnityEngine.Random.value>.48f)Spawn("gem",lane[gemLane],z-4.2f,1.15f);
                if(UnityEngine.Random.value>.65f)Spawn("gem",lane[gemLane],z-7.4f,1.15f);
                if(patternIndex==2||UnityEngine.Random.value>.8f)Spawn("boost",lane[gemLane],z-5.8f,1.08f);
            }
        }
        void Spawn(string kind,float x,float z,float y)
        {
            PrimitiveType type=(kind=="gem"||kind=="boost")?PrimitiveType.Sphere:PrimitiveType.Cube;
            var g=GameObject.CreatePrimitive(type);g.name=kind;g.transform.position=new Vector3(x,y,z);
            g.transform.localScale=(kind=="gem"||kind=="boost")?Vector3.one*(kind=="boost"?.48f:.38f):kind=="block"?new Vector3(1.1f,1.36f,.93f):new Vector3(1.37f,.65f,.73f);
            var m=new Material(Shader.Find("Standard"));m.color=kind=="gem"?new Color(1,.75f,.2f):kind=="boost"?new Color(.45f,.85f,.7f):new Color(.9f,.15f,.5f);g.GetComponent<Renderer>().sharedMaterial=m;
            var c=g.GetComponent<Collider>();if(c)Destroy(c);items.Add(new Item{go=g,kind=kind});
        }
        void TickItems(float dt)
        {
            for(int i=items.Count-1;i>=0;i--)
            {
                var it=items[i];if(!it.go){items.RemoveAt(i);continue;}
                var t=it.go.transform;t.position+=Vector3.forward*speed*dt;
                float px=runner?runner.transform.position.x:0,py=runner?runner.transform.position.y:0;
                if(!it.used&&Mathf.Abs(t.position.z-3)<.75f&&Mathf.Abs(t.position.x-px)<.9f)
                {
                    if((it.kind=="gem"||it.kind=="boost")&&Mathf.Abs(t.position.y-(py+1.05f))<1f)
                    {it.used=true;if(it.kind=="gem"){gems++;score+=50;if(store)store.AddEarnedCrystals(1);}else if(runner)runner.AddJumpBoost();Remove(i);continue;}
                    if(it.kind!="gem"&&it.kind!="boost"&&invulnerable<=0)
                    {it.used=true;if(it.kind=="block"||(it.kind=="barrier"&&py<.82f&&(runner==null||!runner.IsSliding)))Hit();}
                }
                if(t.position.z>5)Remove(i);
            }
        }
        void Hit(){lives--;invulnerable=1.25f;score=Mathf.Max(0,score-100);if(lives<=0){best=Mathf.Max(best,Mathf.FloorToInt(score));PlayerPrefs.SetInt("neon-sprint-3d-best",best);PlayerPrefs.Save();SetState(State.Over);}}
        void Remove(int i){if(items[i].go)Destroy(items[i].go);items.RemoveAt(i);}
        void Clear(){foreach(var i in items)if(i.go)Destroy(i.go);items.Clear();}
        void SetState(State s){state=s;StateChanged?.Invoke(s);}
        void Publish(){HudChanged?.Invoke(Mathf.FloorToInt(score),gems,lives);}
    }
}
