using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    [Serializable] internal sealed class DojoSlot
    {
        public string id;
        public int rank;
        public DojoSlot(string id,int rank=1){this.id=id;this.rank=rank;}
        public string Clip
        {
            get
            {
                switch (id)
                {
                    case "slash":case "reverse":case "thrust":case "rise":case "cleave":return id+rank;
                    default:return id;
                }
            }
        }
    }

    [Serializable] internal sealed class DojoLoadout
    {
        const string Key="Moonwell.Dojo3D.Combo.1";
        public List<DojoSlot> left=new List<DojoSlot>{new DojoSlot("slash"),new DojoSlot("reverse"),new DojoSlot("rise",3),new DojoSlot("cleave",3)};
        public List<DojoSlot> right=new List<DojoSlot>{new DojoSlot("charge",3),new DojoSlot("reverse",6)};
        public int jump=1,dash=1;
        public static DojoLoadout Load(DojoActor actor)
        {
            if (PlayerPrefs.HasKey(Key))
            {
                try
                {
                    var d=JsonUtility.FromJson<DojoLoadout>(PlayerPrefs.GetString(Key));
                    bool Valid(List<DojoSlot> slots) => slots!=null && slots.Count>=1 && slots.Count<=6 &&
                        slots.TrueForAll(s=>s!=null && !string.IsNullOrEmpty(s.id) && s.rank>=1 && s.rank<=6 &&
                            actor.Contains(s.Clip) && actor[s.Clip].key!=null && s.Clip!="perfect" && s.Clip!="miss");
                    if (d!=null && d.jump>=1 && d.jump<=6 && d.dash>=1 && d.dash<=6 && Valid(d.left) && Valid(d.right))return d;
                }
                catch (ArgumentException){ }
            }
            return new DojoLoadout();
        }
        public void Save()
        {
            PlayerPrefs.SetString(Key,JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
