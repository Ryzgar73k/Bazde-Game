using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

// Original plucked-string and frame-drum sketches, used only when the music slot is empty.
public static class TrailMusic
{
    static readonly Dictionary<int,AudioClip> loops=new();
    static readonly int[][] Phrases={
        new[]{0,7,12,10, 7,5,3,5, 7,10,7,5, 3,2,0,-5},
        new[]{0,2,3,7, 5,3,2,0, 7,8,7,3, 5,3,2,-5},
        new[]{0,1,4,5, 7,8,7,5, 4,1,4,7, 5,4,1,0},
        new[]{0,7,3,10, 12,10,7,3, 5,7,8,5, 3,5,2,0},
        new[]{0,5,7,10, 12,14,15,12, 10,7,5,7, 10,7,5,3}
    };
    public static AudioClip Get(MusicTrack track){
        LevelCatalog.TryParseLevelNumber(SceneManager.GetActiveScene().name,out int level);
        int zone=track==MusicTrack.MainMenu?0:track==MusicTrack.Finale?4:level<5?1:level<9?2:3;
        if(loops.TryGetValue(zone,out var clip) && clip)return clip;
        const int rate=22050;
        int step=(int)(rate*(zone==0?.344f:zone==4?.236f:.287f));
        float[] mix=new float[step*64];
        var rng=new System.Random(17+zone);
        for(int j=0;j<64;j++){
            int note=Phrases[zone][j%16]+(j>=32 && j<48?5:0);
            double hz=196*System.Math.Pow(2,note/12.0);
            int length=step*3;
            double phase=0,inc=2*System.Math.PI*hz/rate;
            for(int k=0;k<length;k++){
                float t=k/(float)rate;
                phase+=inc;
                double pluck=(System.Math.Sin(phase)+.39*System.Math.Sin(phase*2.001)+.17*System.Math.Sin(phase*3.003))*System.Math.Exp(-7*t);
                double beat=j%4==0?.105*System.Math.Sin(2*System.Math.PI*(65*t+2*(1-System.Math.Exp(-23*t))))*System.Math.Exp(-14*t):0;
                if(j%4==2 && k<1800)beat+=.035*(rng.NextDouble()-.5)*System.Math.Exp(-40*t);
                if(j%8==7)pluck=0;
                mix[(j*step+k)%mix.Length]+=(float)((.093*pluck+beat)*System.Math.Min(1,t*220)*System.Math.Min(1,(length-k)/280.0));
            }
        }
        clip=AudioClip.Create("Zagros "+zone,mix.Length,1,rate,false);
        clip.SetData(mix,0);loops[zone]=clip;return clip;
    }
}
