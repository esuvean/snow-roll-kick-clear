// 저장할 내용. 휴대폰과 PC 모두 PlayerPrefs(기기 안)에 자동 저장돼요.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnowKick
{
    [Serializable] public class StuckSave { public string t; public float k; public int i; public int v; public Vector3 u; }
    [Serializable] public class BallSave
    {
        public float x, z, g, rt, xd, ov; public int n, cnt, bank, cn; public bool head; public Quaternion R = Quaternion.identity;
        public List<StuckSave> st = new List<StuckSave>();
    }
    [Serializable] public class ObSave { public int i, s; public float x, z; }
    [Serializable] public class MapStore
    {
        public bool has; public string m = ""; public List<BallSave> balls = new List<BallSave>(); public List<ObSave> ob = new List<ObSave>();
        public int miles, round = 1, doneRound = -1, pc; public bool cleared;
    }
    [Serializable] public class EggSave { public bool has, off; public float x, z, a, h; }

    [Serializable] public class SaveState
    {
        public int v = 1;
        public int coin, map, unl, tut, day = 1, wx, kicks, stk;
        public float t = 50, time, x = -.8f, z = 1.9f, a;
        public bool mute, cleared, ending;
        public string evs = ""; // 찾은 이벤트 (|키| 형식)
        public int miles, round = 1, doneRound = -1;
        public int clover, magnet, glove, shoe = 1;
        public int[] dex = new int[50];
        public bool[] hid = new bool[50];
        public bool[] dexDone = new bool[6];
        public EggSave egg = new EggSave();
        public MapStore[] store = new MapStore[20];
        public int dog; // 맵 18 목장 강아지: 0 처음, 1 친구, 2 떠남
        public string swept = "", chest = ""; // chest = 맵 15에서 연 보물상자
        public bool[] seen60 = new bool[20];

        public SaveState() { for (int i = 0; i < store.Length; i++) store[i] = new MapStore(); }

        public int Gear(string k) => k == "clover" ? clover : k == "magnet" ? magnet : k == "glove" ? glove : shoe;
        public void SetGear(string k, int v) { if (k == "clover") clover = v; else if (k == "magnet") magnet = v; else if (k == "glove") glove = v; else shoe = v; }

        public void Fix()
        {
            if (dex == null || dex.Length != 50) { var d = new int[50]; if (dex != null) Array.Copy(dex, d, Mathf.Min(50, dex.Length)); dex = d; }
            if (hid == null || hid.Length != 50) hid = new bool[50];
            if (dexDone == null || dexDone.Length != 6) dexDone = new bool[6];
            if (seen60 == null || seen60.Length != 20) seen60 = new bool[20];
            if (egg == null) egg = new EggSave();
            if (store == null || store.Length != 20) { var s = new MapStore[20]; for (int i = 0; i < 20; i++) s[i] = store != null && i < store.Length && store[i] != null ? store[i] : new MapStore(); store = s; }
            for (int i = 0; i < 20; i++) if (store[i] == null) store[i] = new MapStore();
            if (shoe < 1) shoe = 1;
            if (map >= Maps.ReadyCount) map = 0;
            if (unl >= Maps.ReadyCount) unl = Maps.ReadyCount - 1;
        }
    }
}
