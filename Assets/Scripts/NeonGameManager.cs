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
        public NeonAudioSettings audioSettings;
        public NeonEnvironmentController environment;
        public int CurrentLevel => level;
        public float startSpeed=16f,maxSpeed=35f;
        public int startingLives=3;
        class Item { public GameObject go;public string kind;public bool used; }
        readonly List<Item> items=new List<Item>();
        readonly float[] lane={-2.9f,0,2.9f};
        static Material gemMaterial, blockMaterial, barrierMaterial;
        State state=State.Menu;
        public bool IsRunning => state == State.Running;
        public bool CanStartRun => state == State.Menu || state == State.Over;
        float score,elapsed,speed,spawn,invulnerable;
        int lives,gems,level=1,best;
        void Awake(){Application.targetFrameRate=60;QualitySettings.vSyncCount=0;Screen.sleepTimeout=SleepTimeout.NeverSleep;if(!runner)runner=FindAnyObjectByType<NeonRunnerController>();if(!store)store=FindObjectOfType<NeonCosmeticStore>();if(!audioSettings)audioSettings=FindObjectOfType<NeonAudioSettings>();if(!environment)environment=FindObjectOfType<NeonEnvironmentController>();best=PlayerPrefs.GetInt("neon-sprint-3d-best",0);}
        void OnEnable(){if(store)store.AppearanceChanged+=ApplyAppearance;}
        void OnDisable(){if(store)store.AppearanceChanged-=ApplyAppearance;}
        void ApplyAppearance(RunnerAppearance appearance){if(runner)runner.ApplyAppearance(appearance);}
        void Start(){if(runner&&store)runner.ApplyAppearance(store.Appearance);if(environment)environment.SetLevel(level);}
        public void StartRun()
        {
            Clear();score=elapsed=0;gems=0;level=1;lives=startingLives;speed=startSpeed;spawn=.7f;invulnerable=0;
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
            if(next>level){level=next;if(store)store.UpdateHighestLevel(level);if(environment)environment.SetLevel(level);}
            if(runner)runner.Tick(dt,true);
            spawn-=dt;if(spawn<=0){SpawnPattern();spawn=Mathf.Max(.95f,1.55f-elapsed*.007f)+UnityEngine.Random.Range(0,.48f);}
            TickItems(dt);Publish();
        }
        void SpawnPattern()
        {
            int blocked=UnityEngine.Random.Range(0,3);float z=-62;
            Spawn("block",lane[blocked],z,.7f);
            int gemLane=(blocked+1+UnityEngine.Random.Range(0,2))%3;
            if(UnityEngine.Random.value>.2f){for(int i=0;i<3;i++)Spawn("gem",lane[gemLane],z-1-i*3.2f,1.15f);}
            if(UnityEngine.Random.value>.8f)Spawn("barrier",lane[(blocked+1)%3],z-15,.45f);
        }
        void Spawn(string kind,float x,float z,float y)
        {
            PrimitiveType type=kind=="gem"?PrimitiveType.Sphere:PrimitiveType.Cube;
            var g=GameObject.CreatePrimitive(type);g.name=kind;g.transform.position=new Vector3(x,y,z);
            g.transform.localScale=kind=="gem"?Vector3.one*.38f:kind=="block"?new Vector3(1.1f,1.36f,.93f):new Vector3(1.37f,.65f,.73f);
            Material m=kind=="gem"?SharedMaterial(ref gemMaterial,new Color(1,.75f,.2f)):kind=="block"?SharedMaterial(ref blockMaterial,new Color(.9f,.15f,.5f)):SharedMaterial(ref barrierMaterial,new Color(.2f,.8f,1f));
            var renderer=g.GetComponent<Renderer>();if(renderer&&m)renderer.sharedMaterial=m;
            var c=g.GetComponent<Collider>();if(c)Destroy(c);items.Add(new Item{go=g,kind=kind});
        }
        static Material SharedMaterial(ref Material cached,Color color)
        {
            if(cached)return cached;
            Shader shader=Shader.Find("Standard");
            if(shader==null)shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null)return null;
            cached=new Material(shader);cached.color=color;return cached;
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
                    if(it.kind=="gem"&&Mathf.Abs(t.position.y-(py+1.05f))<1f)
                    {it.used=true;gems++;score+=50;if(store)store.AddEarnedCrystals(1);Remove(i);continue;}
                    if(it.kind!="gem")
                    {
                        it.used=true;
                        bool obstacleHit = it.kind=="block" ? py<.88f : !runner || !runner.IsSliding;
                        if(obstacleHit&&invulnerable<=0)Hit();
                    }
                }
                if(t.position.z>5)Remove(i);
            }
        }
        void Hit(){if(audioSettings)audioSettings.Vibrate();lives--;invulnerable=1.25f;score=Mathf.Max(0,score-100);if(lives<=0){best=Mathf.Max(best,Mathf.FloorToInt(score));PlayerPrefs.SetInt("neon-sprint-3d-best",best);PlayerPrefs.Save();SetState(State.Over);}}
        void Remove(int i){if(items[i].go)Destroy(items[i].go);items.RemoveAt(i);}
        void Clear(){foreach(var i in items)if(i.go)Destroy(i.go);items.Clear();}
        void SetState(State s){state=s;StateChanged?.Invoke(s);}
        void Publish(){HudChanged?.Invoke(Mathf.FloorToInt(score),gems,lives);}
    }
}
