using System.Collections;
using UnityEngine;

namespace AD
{
    /// The bits that make money worth chasing: coin combos, stomp chains, power-ups,
    /// bump boxes and the star rating at the end of each chapter.
    public partial class GameManager
    {
        [Header("Fun")]
        public float comboWindow = 1.2f;
        public int maxCombo = 5;
        public float speedBoost = 1.35f;

        int _combo, _stompChain, _coinsTaken;
        float _lastCoinT = -9;
        public float SpeedT { get; private set; }
        public float MagnetT { get; private set; }
        public bool Shield { get; private set; }
        public bool MagnetOn => MagnetT > 0 && Playing;
        public int CoinsTaken => _coinsTaken;

        void ResetFun()
        {
            _combo = 0; _stompChain = 0; _coinsTaken = 0; _lastCoinT = -9;
            SpeedT = 0; MagnetT = 0; Shield = false;
            _ui.SetPowers(0, 0, false);
            _ui.SetCombo(0, 0);
        }

        /// A coin was picked up. Grab them quickly one after another for a multiplier.
        public void CollectCoin(Vector3 at)
        {
            _combo = Time.time - _lastCoinT < comboWindow ? Mathf.Min(_combo + 1, maxCombo) : 1;
            _lastCoinT = Time.time;
            _coinsTaken++;
            AddMoney(Chapter.coinValue * _combo, at);
            _ui.SetCombo(_combo, comboWindow);
            Sfx.Play("coin" + _combo, 0.35f);
            if (_combo > 1) Fx.PopText($"x{_combo} COMBO", at + Vector3.up * 1.4f, ComboColor(_combo), 0.9f);
        }

        static Color ComboColor(int n) => n switch
        {
            2 => new Color(1f, 0.9f, 0.3f),
            3 => new Color(1f, 0.65f, 0.2f),
            4 => new Color(1f, 0.4f, 0.4f),
            _ => new Color(1f, 0.45f, 0.95f)
        };

        /// Jumped on a hurdle. Bounce from one to the next without landing for a bigger bonus.
        public void OnStomp(Vector3 at)
        {
            _stompChain++;
            int reward = Chapter.coinValue * 2 * _stompChain;
            AddMoney(reward, at + Vector3.up * 0.6f);
            if (_stompChain > 1) Fx.PopText($"{_stompChain}x STOMP CHAIN", at + Vector3.up * 2.2f, new Color(0.6f, 1f, 0.4f), 1f);
            StartCoroutine(HitStop(0.06f));
        }

        public void OnLanded() => _stompChain = 0;

        IEnumerator HitStop(float seconds)
        {
            if (_mode != Mode.Play) yield break;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(seconds);
            if (_mode == Mode.Play) Time.timeScale = 1;
        }

        /// Returns true if a shield soaked up the hit (no money lost).
        public bool TryShield(Vector3 at)
        {
            if (!Shield) return false;
            Shield = false;
            Fx.Burst(PlayerPos + Vector3.up, new Color(0.45f, 0.8f, 1f), 18, 6f);
            Fx.PopText("SHIELD!", PlayerPos + Vector3.up * 2.4f, new Color(0.5f, 0.85f, 1f), 1f);
            Sfx.Play("shield", 0.4f);
            _ui.SetPowers(SpeedT, MagnetT, Shield);
            return true;
        }

        /// id: speed, magnet, shield (or random). seconds: how long it lasts (shield lasts until hit).
        public void GivePower(string id, float seconds, Vector3 at)
        {
            if (id == "random") id = new[] { "speed", "magnet", "shield" }[Random.Range(0, 3)];
            string label;
            switch (id)
            {
                case "speed": SpeedT = Mathf.Max(SpeedT, seconds > 0 ? seconds : 10); label = "SPEED BOOST!"; break;
                case "magnet": MagnetT = Mathf.Max(MagnetT, seconds > 0 ? seconds : 12); label = "COIN MAGNET!"; break;
                default: Shield = true; label = "SHIELD!"; break;
            }
            Sfx.Play("power", 0.45f);
            Fx.Burst(PlayerPos + Vector3.up, new Color(1f, 0.95f, 0.5f), 20, 6f);
            Fx.PopText(label, PlayerPos + Vector3.up * 2.6f, Color.white, 1.2f);
            _ui.SetPowers(SpeedT, MagnetT, Shield);
        }

        void UpdateFun()
        {
            if (!Playing || _player == null) return;
            if (SpeedT > 0) { SpeedT -= Time.deltaTime; if (SpeedT <= 0) Say("Speed boost wore off.", "#ffffff", 1.5f); }
            if (MagnetT > 0) { MagnetT -= Time.deltaTime; if (MagnetT <= 0) Say("Coin magnet wore off.", "#ffffff", 1.5f); }
            _player.Boost = SpeedT > 0 ? speedBoost : 1f;
            _player.ShieldOn = Shield;
            _ui.SetPowers(SpeedT, MagnetT, Shield);
        }

        // ------------------------------------------------------------------ stars

        public static int BestStars(string id) => PlayerPrefs.GetInt("ad_stars_" + id, 0);
        public static int BestSavings(string id) => PlayerPrefs.GetInt("ad_best_" + id, -1);

        /// One star for finishing, one for grabbing most of the coins, one for every postcard.
        IEnumerator Tally()
        {
            int total = Mathf.Max(1, _level.coinCount + _level.boxCoins);
            float share = (float)_coinsTaken / total;
            bool coins = share >= 0.8f;
            bool cards = _postcardsFound >= _level.postcardCount;
            int stars = 1 + (coins ? 1 : 0) + (cards ? 1 : 0);

            int prevStars = BestStars(Chapter.id), prevBest = BestSavings(Chapter.id);
            bool newBest = State.money > prevBest;
            PlayerPrefs.SetInt("ad_stars_" + Chapter.id, Mathf.Max(prevStars, stars));
            if (newBest) PlayerPrefs.SetInt("ad_best_" + Chapter.id, State.money);
            PlayerPrefs.Save();

            string body =
                $"Reached the goal\n" +
                $"Coins grabbed: {_coinsTaken} / {total}  {(coins ? "(80%+)" : "(get 80% for a star)")}\n" +
                $"Postcards found: {_postcardsFound} / {_level.postcardCount}\n\n" +
                $"Money left: {Chapter.Money(State.money)}" + (newBest ? "   NEW BEST!" : $"   (best {Chapter.Money(Mathf.Max(prevBest, 0))})");
            _mode = Mode.Story;
            _ui.ShowTally($"Chapter {Chapter.number}: {Chapter.title}", body, stars);
            Sfx.Play("win", 0.4f);
            yield return WaitConfirm();
            _ui.HideCard();
        }
    }
}
