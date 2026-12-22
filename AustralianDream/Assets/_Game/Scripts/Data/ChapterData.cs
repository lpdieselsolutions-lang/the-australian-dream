using System;
using UnityEngine;

namespace AD
{
    // Plain data classes that mirror the chapter JSON files in Resources/Chapters.
    // Adding a chapter = adding a JSON file there (numbered 03-..., 04-...). See README.

    [Serializable] public class ChapterData
    {
        public string id;
        public int number;
        public string title;
        public string currency = "AUD";   // "EUR" or "AUD"
        public int startMoney;
        public int coinValue = 5;
        public string brokeText;
        public string[] intro;
        public string[] outro;
        public ZoneData[] zones;
        public BlockData[] blocks;
        public EnemyData[] enemies;
        public ObjectData[] objects;
        public PostcardData[] postcards;
        public GoalData goal;
        public string vehicle;        // "" = on foot, "motorbike"
        public HudItem[] hud;         // extra counters on screen, e.g. CVs dropped
        public string[] followers;    // riders/friends who are with you from the start
        public string cutsceneAfter;  // e.g. "flight-to-sydney"

        public string Money(int amount) => currency == "EUR" ? $"€{amount}" : $"A${amount}";
    }

    [Serializable] public class ZoneData
    {
        public int from;          // first map column of this zone
        public string theme;      // nl, vietnam, suburb, city
        public string name;
        public float speed;       // run speed multiplier, 0 = normal
        public string enterText;
        public DrainData drain;
    }

    [Serializable] public class DrainData
    {
        public float every;       // seconds
        public string requireFlag; // only drains once this flag is set (e.g. checked in at the hostel)
        public DrainItem[] items;
    }

    [Serializable] public class HudItem
    {
        public string label;
        public string count;      // show a counter
        public string flag;       // or show a tick when this flag is set
        public int target;        // optional: "3 / 5"
    }

    [Serializable] public class DrainItem { public int amount; public string text; }

    [Serializable] public class BlockData { public string[] rows; }

    [Serializable] public class EnemyData
    {
        public string key;
        public string sprite;
        public float speed;       // pixels per second in the old version; divided by 32 for units
        public int cost;
        public bool fly;
        public float range;
        public string hitText;
        public string stompText;
        public string harmlessIf;
        public string friendlyText;
    }

    [Serializable] public class ObjectData
    {
        public string key;
        public string sprite;
        public string label;
        public bool once;
        public ActionData[] actions;
    }

    [Serializable] public class ActionData
    {
        // op: money | say | sayOne | flag | count | loseUpTo | follower | hide
        //     power (name: speed | magnet | shield | random, amount: seconds)
        //     requireMoney | requireFlag | requireNoFlag | requireCount
        // Text can use {money} and {count} (the count named in "name").
        public string op;
        public string[] texts;    // sayOne: a different line per visit
        public int amount;
        public string text;
        public string color;
        public string name;
    }

    [Serializable] public class PostcardData { public string tag; public string text; }

    [Serializable] public class GoalData
    {
        public string sprite;
        public string label;
        public int requireMoney;
        public string requireMoneyText;
        public string requireFlag;
        public string requireFlagText;
        public ActionData[] requires;   // extra require* checks before you can finish
        public ActionData[] onReach;
        public string successText;
    }

    [Serializable] public class EndingData { public string[] pages; }

    public static class ColorUtil
    {
        public static Color Parse(string hex, Color fallback)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var c)) return c;
            return fallback;
        }
    }
}
