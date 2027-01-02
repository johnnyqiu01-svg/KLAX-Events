using System;
using System.Collections.Generic;

namespace KLAX {
    public enum Incident { Winds, Fog, Presidential, Wildfire, Inspection, Rush, Evening, Preference, Shore, Ocean, Rescue, Medical, Crossing, Wake, Stadium, Quake, Engine, Birds, PresidentialOut, Fuel, Catalina, SantaMonica, Radio, Missed, Bank, Debris, Coastal }
    public sealed class Dispatch {
        public static readonly string[] Names = {
            "Santa Ana winds", "Marine layer", "Air Force One",
            "Wildfire emergency", "Runway inspection", "Pacific arrival rush",
            "Pacific evening bank", "Runway preferences", "Shoreline departure", "Over-ocean operations", "Bay rescue",
            "Medical diversion", "VFR crossing", "Heavy wake", "Stadium flyover", "Earthquake inspections",
            "Engine failure","Bird strike","Presidential departure","Low fuel","Catalina shuttle","Santa Monica traffic","Radio failure","Missed approach","LAX departure bank","Runway debris","Coastal helicopter transit"
        };
        readonly Random rng;
        readonly Random variation;
        readonly int[] previous = new int[Names.Length];
        public int Variant {get; private set;}
        readonly int gapMin,gapMax;
        readonly List<Incident> deck = new List<Incident>();
        public Incident Current {get; private set;}
        public int Duration {get; private set;}
        public int Runway {get; private set;}
        public float Remaining {get; private set;}
        public bool Active {get; private set;}
        public Dispatch(int seed,int firstMin=45,int firstMax=75,int restMin=60,int restMax=150) {
            rng = new Random(seed);
            variation = new Random(seed ^ 0x572C61);
            firstMin=Math.Max(5,Math.Min(3600,firstMin));
            firstMax=Math.Max(firstMin,Math.Min(3600,firstMax));
            gapMin=Math.Max(5,Math.Min(3600,restMin));
            gapMax=Math.Max(gapMin,Math.Min(3600,restMax));
            Remaining = rng.Next(firstMin,firstMax+1);
        }
        public bool Due(float delta) {
            Remaining -= Math.Max(0,delta);
            return Remaining <= 0;
        }
        public void Begin() {
            if(Active) throw new InvalidOperationException("Incident already running");
            if(deck.Count==0) {
                for(int i=0;i<Names.Length;i++) deck.Add((Incident)i);
                // Avoid the same event twice across the shuffle boundary.
                if(Duration!=0) deck.Remove(Current);
                int pick=rng.Next(deck.Count);
                Incident first=deck[pick];
                deck.RemoveAt(pick);
                if(Duration!=0) deck.Add(Current);
                Current=first;
            } else {
                int pick=rng.Next(deck.Count);
                Current=deck[pick];
                deck.RemoveAt(pick);
            }
            Prepare();
        }
        internal void Force(Incident k){
            if(Active)throw new InvalidOperationException();
            Current=k;Prepare();
        }
        internal void Wait(int lo,int hi){Remaining=rng.Next(lo,hi+1);}
        void Prepare(){
            Runway=rng.Next(4);
            // Keep the traffic schedule independent of route selection. A return
            // visit changes the location even if the direction also changes.
            int index=(int)Current, count=Current==Incident.Presidential?5:4;
            int last=previous[index]-1;
            Variant=variation.Next(last<0?count:count-1);
            if(last>=0 && Variant>=last)Variant++;
            previous[index]=Variant+1;
            if((Current==Incident.Rescue||Current==Incident.Crossing||Current==Incident.Stadium||Current==Incident.SantaMonica||Current==Incident.Catalina||Current==Incident.Coastal)
                && variation.Next(2)==1)Variant+=4;
            Duration=(int)Current>=6 ? new[]{82,100,105,90,83,120,62,120,55,96,145,65,92,100,63,75,55,85,86,54,68}[(int)Current-6]
                    : Current==Incident.Inspection ? rng.Next(60,91)
                    : Current==Incident.Presidential ? 110
                    : Current==Incident.Rush ? 65 : rng.Next(70,96);
            if(Current==Incident.Preference||Current==Incident.Shore||Current==Incident.Ocean)
                Duration+=4*Variant-6;
            Remaining=Duration;
            Active=true;
        }
        internal void EnsureTime(int seconds){
            if(Remaining>=seconds)return;
            int extra=(int)Math.Ceiling(seconds-Remaining);
            Duration+=extra;Remaining+=extra;
        }
        public void End() {
            Active=false;
            Remaining=rng.Next(gapMin,gapMax+1);
        }
    }
}
