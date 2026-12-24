using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSprint
{
    [Serializable] public class RunnerAppearance
    {
        public string character="character_nova", hat="none", jacket="none", shoes="none", board="none";
        public string gender="female", face="medium", hair="short", hairColor="brown";
    }

    [Serializable] public class CosmeticItem
    {
        public string id, slot, title, description;
        public int cost, level, earlyCost;
        public CosmeticItem(string i,string s,string t,string d,int c,int l,int e)
        { id=i;slot=s;title=t;description=d;cost=c;level=l;earlyCost=e; }
    }

    [Serializable] class StringList { public List<string> items=new List<string>(); }

    public sealed class NeonCosmeticStore : MonoBehaviour
    {
        const string WalletKey="neon-sprint-3d-crystals";
        const string OwnedKey="neon-sprint-3d-owned-cosmetics";
        const string EquippedKey="neon-sprint-3d-equipped-cosmetics";
        const string DailyKey="neon-sprint-3d-daily-claim";
        const string TrialKey="neon-sprint-3d-daily-trial";
        const string AppearanceKey="neon-sprint-3d-free-appearance";
        const string LevelKey="neon-sprint-3d-highest-level";
        const string TotalScoreKey="neon-total-career-score";
        const string RewardAdDateKey="neon-cosmetic-ad-date";
        const string RewardAdCountKey="neon-cosmetic-ad-count";
        public const int MaxCosmeticRewardAdsPerDay=3;

        public event Action<int> WalletChanged;
        public event Action<RunnerAppearance> AppearanceChanged;
        public int Wallet { get; private set; }
        public int HighestLevel { get; private set; }=1;
        public int TotalCareerScore { get; private set; }
        public RunnerAppearance Appearance { get; private set; }=new RunnerAppearance();
        readonly List<CosmeticItem> catalog=new List<CosmeticItem>{
            new CosmeticItem("character_nova","character","Kıvılcım","Başlangıç karakterin",0,1,0),
            new CosmeticItem("hat_park","hat","Şehir şapkası","Sade başlangıç şapkası",25,1,40),
            new CosmeticItem("jacket_park","jacket","Günlük ince ceket","Temel koşu ceketi",35,1,55),
            new CosmeticItem("shoes_park","shoes","Basit koşu ayakkabısı","Hafif ayakkabı",30,1,50),
            new CosmeticItem("hat_cap","hat","Günlük şapka","Sade siperlik",180,2,330),
            new CosmeticItem("hat_beanie","hat","Örgü bere","Şehir beresi",300,4,520),
            new CosmeticItem("jacket_tide","jacket","Kıyı ceketi","Mavi-yeşil üst",420,6,720),
            new CosmeticItem("shoes_mint","shoes","Nane spor ayakkabı","Hafif ve rahat",520,8,900),
            new CosmeticItem("character_sage","character","Ada","Adaçayı tonlarında koşucu",800,10,1400),
            new CosmeticItem("jacket_clay","jacket","Kil rengi kazak","Sıcak tonlu kazak",950,12,1600),
            new CosmeticItem("shoes_amber","shoes","Kehribar spor ayakkabı","Sıcak tonlu ayakkabı",1100,15,1900),
            new CosmeticItem("board_moon","board","Ay kaykayı","Kaykay görünümü",1500,18,2500),
            new CosmeticItem("character_dusk","character","Alacakaranlık","Farklı koşucu",2000,22,3400)
        };
        HashSet<string> owned=new HashSet<string>{"character_nova"};

        [Serializable] class Equipment { public string character="character_nova",hat="none",jacket="none",shoes="none",board="none"; }
        [Serializable] class Trial { public string date,id,slot,previous; }
        [Serializable] class Look { public string gender="female",face="medium",hair="short",hairColor="brown"; }
        Equipment equipment=new Equipment(); Trial trial; Look look=new Look();

        void Awake()
        {
            Wallet=Mathf.Max(0,PlayerPrefs.GetInt(WalletKey,0));
            HighestLevel=Mathf.Max(1,PlayerPrefs.GetInt(LevelKey,1));
            TotalCareerScore=Mathf.Max(0,PlayerPrefs.GetInt(TotalScoreKey,0));
            try {
                var data=JsonUtility.FromJson<StringList>(PlayerPrefs.GetString(OwnedKey,""));
                if(data!=null&&data.items!=null) foreach(var id in data.items) if(catalog.Exists(x=>x.id==id)) owned.Add(id);
                var e=JsonUtility.FromJson<Equipment>(PlayerPrefs.GetString(EquippedKey,""));
                if(e!=null) equipment=e;
                var l=JsonUtility.FromJson<Look>(PlayerPrefs.GetString(AppearanceKey,""));
                if(l!=null) look=l;
                trial=JsonUtility.FromJson<Trial>(PlayerPrefs.GetString(TrialKey,""));
            } catch { }
            ValidateEquipment();
            ExpireTrial();
            Notify();
        }
        public IReadOnlyList<CosmeticItem> Catalog=>catalog;
        public bool IsOwned(string id)=>owned.Contains(id);
        public void AddEarnedCrystals(int amount=1)
        {
            if(amount<=0)return;
            Wallet=checked(Wallet+amount); PlayerPrefs.SetInt(WalletKey,Wallet); PlayerPrefs.Save();
            WalletChanged?.Invoke(Wallet);
        }
        // Invoke only after a real, verified store receipt.
        public void AddVerifiedPurchase(string productId)
        {
            int amount=productId=="neon_crystals_200"?200:productId=="neon_crystals_450"?450:
                productId=="neon_crystals_1000"?1000:productId=="neon_crystals_1650"?1650:0;
            if(amount>0)AddEarnedCrystals(amount);
        }
        public void RecordRunScore(int amount)
        {
            if(amount<=0)return;
            TotalCareerScore=Mathf.Min(int.MaxValue-amount,TotalCareerScore)+amount;
            PlayerPrefs.SetInt(TotalScoreKey,TotalCareerScore);PlayerPrefs.Save();
        }
        public int ScoreRequirement(CosmeticItem item)=>item==null?int.MaxValue:Mathf.Max(250,item.level*350);
        public bool CanUnlockByScore(string id)
        {
            var item=catalog.Find(x=>x.id==id);
            return item!=null&&!owned.Contains(id)&&TotalCareerScore>=ScoreRequirement(item);
        }
        public bool UnlockByScore(string id,out string result)
        {
            var item=catalog.Find(x=>x.id==id);
            if(item==null){result="Ürün bulunamadı.";return false;}
            if(owned.Contains(id)){Equip(item);result=item.title+" zaten açık.";return true;}
            int required=ScoreRequirement(item);
            if(TotalCareerScore<required){result="Gerekli toplam puan: "+required+".";return false;}
            owned.Add(id);SetSlot(item.slot,id);trial=null;Save();Notify();
            result=item.title+" puan başarısıyla açıldı ve giydirildi.";return true;
        }
        public int RewardedAdsUsedToday
        {
            get
            {
                string today=DateTime.Now.ToString("yyyy-MM-dd");
                if(PlayerPrefs.GetString(RewardAdDateKey,"")!=today)return 0;
                return Mathf.Clamp(PlayerPrefs.GetInt(RewardAdCountKey,0),0,MaxCosmeticRewardAdsPerDay);
            }
        }
        public bool UnlockWithRewardedAd(string id,out string result)
        {
            var item=catalog.Find(x=>x.id==id);
            if(item==null){result="Ürün bulunamadı.";return false;}
            if(owned.Contains(id)){Equip(item);result=item.title+" zaten açık.";return true;}
            if(RewardedAdsUsedToday>=MaxCosmeticRewardAdsPerDay){result="Günlük reklamla açma sınırı doldu.";return false;}
            string today=DateTime.Now.ToString("yyyy-MM-dd");
            PlayerPrefs.SetString(RewardAdDateKey,today);
            PlayerPrefs.SetInt(RewardAdCountKey,RewardedAdsUsedToday+1);
            owned.Add(id);SetSlot(item.slot,id);trial=null;Save();Notify();
            result=item.title+" ödüllü reklamla açıldı ve giydirildi.";return true;
        }
        public void UpdateHighestLevel(int value)
        {
            if(value<=HighestLevel)return;
            HighestLevel=value;PlayerPrefs.SetInt(LevelKey,value);PlayerPrefs.Save();
        }
        public bool UnlockAndEquip(string id,out string result)
        {
            var item=catalog.Find(x=>x.id.Equals(id,StringComparison.OrdinalIgnoreCase));
            if(item==null){result="Ürün bulunamadı.";return false;}
            if(owned.Contains(id)){Equip(item);result=item.title+" giydirildi.";return true;}
            int price=HighestLevel>=item.level?item.cost:item.earlyCost;
            if(Wallet<price){result="Kristalin yetmiyor.";return false;}
            Wallet-=price;owned.Add(id);SetSlot(item.slot,id);trial=null;Save();
            WalletChanged?.Invoke(Wallet);Notify();result=item.title+" açıldı ve giydirildi.";return true;
        }
        public bool EquipOwned(string id)
        {
            var item=catalog.Find(x=>x.id==id);
            if(item==null||!owned.Contains(id))return false;
            Equip(item);return true;
        }
        public bool ClaimDailyOutfit(out string result)
        {
            string today=DateTime.Now.ToString("yyyy-MM-dd");
            if(PlayerPrefs.GetString(DailyKey,"")==today){result="Bugünkü ödül zaten alındı.";return false;}
            string[] ids={"daily_cap","daily_jacket","daily_shoes"};
            string[] slots={"hat","jacket","shoes"};
            int index=(int)(DateTime.Now.Date.Ticks/TimeSpan.TicksPerDay)%3;
            trial=new Trial{date=today,id=ids[index],slot=slots[index],previous=GetSlot(slots[index])};
            SetSlot(trial.slot,trial.id);PlayerPrefs.SetString(DailyKey,today);Save();
            result="Günlük kıyafetin gece yarısına kadar kullanılabilir.";Notify();return true;
        }
        public void SetAppearance(string gender,string face,string hair,string hairColor="brown")
        {
            look.gender=gender=="male"?"male":"female";
            look.face=Array.IndexOf(new[]{"light","medium","warm","deep"},face)>=0?face:"medium";
            look.hair=Array.IndexOf(new[]{"short","long","long_wavy","ponytail","bun","braids","bob","afro","undercut","curly","crew_cut","fade","quiff","slick_back","pixie","layered","twin_tails"},hair)>=0?hair:"short";
            look.hairColor=Array.IndexOf(new[]{"black","brown","blonde","auburn","silver","blue","pink"},hairColor)>=0?hairColor:"brown";
            Save();Notify();
        }
        void Equip(CosmeticItem item){SetSlot(item.slot,item.id);if(trial!=null&&trial.slot==item.slot)trial=null;Save();Notify();}
        void SetSlot(string slot,string id)
        {
            switch(slot){case "hat":equipment.hat=id;break;case "jacket":equipment.jacket=id;break;case "shoes":equipment.shoes=id;break;case "board":equipment.board=id;break;default:equipment.character=id;break;}
        }
        string GetSlot(string slot)=>slot=="hat"?equipment.hat:slot=="jacket"?equipment.jacket:slot=="shoes"?equipment.shoes:slot=="board"?equipment.board:equipment.character;
        void ValidateEquipment()
        {
            foreach(string slot in new[]{"hat","jacket","shoes","board","character"})
            { string id=GetSlot(slot);if(id=="none")continue;if(!owned.Contains(id)&&!(trial!=null&&trial.id==id))SetSlot(slot,slot=="character"?"character_nova":"none"); }
        }
        void ExpireTrial()
        {
            if(trial==null||trial.date==DateTime.Now.ToString("yyyy-MM-dd"))return;
            if(GetSlot(trial.slot)==trial.id)SetSlot(trial.slot,owned.Contains(trial.previous)?trial.previous:"none");
            trial=null;Save();
        }
        void Save()
        {
            PlayerPrefs.SetInt(WalletKey,Wallet);
            PlayerPrefs.SetString(OwnedKey,JsonUtility.ToJson(new StringList{items=new List<string>(owned)}));
            PlayerPrefs.SetString(EquippedKey,JsonUtility.ToJson(equipment));
            PlayerPrefs.SetString(AppearanceKey,JsonUtility.ToJson(look));
            PlayerPrefs.SetString(TrialKey,trial==null?"":JsonUtility.ToJson(trial));
            PlayerPrefs.Save();
        }
        void Notify()
        {
            ExpireTrial();
            Appearance=new RunnerAppearance{character=equipment.character,hat=equipment.hat,jacket=equipment.jacket,shoes=equipment.shoes,board=equipment.board,gender=look.gender,face=look.face,hair=look.hair,hairColor=look.hairColor};
            AppearanceChanged?.Invoke(Appearance);WalletChanged?.Invoke(Wallet);
        }
    }
}
