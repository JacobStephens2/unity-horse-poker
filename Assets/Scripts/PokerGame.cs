using System.Collections.Generic;
using UnityEngine;

namespace CardGame
{
    // Drives the HORSE table: renders the procedural poker table, paces the AI, and handles touch input.
    public class PokerGame : MonoBehaviour
    {
        private HorseTable _table;
        private MusicPlayer _music;
        private GameObject _dyn;
        private float _hH, _hW, _aspect;
        private float _timer;

        private TextMesh _variantLabel, _handLabel, _potLabel, _msgLabel;
        private TouchButton _btnFold, _btnCall, _btnRaise, _btnDeal;
        private Sprite _face, _back;

        private int _lastHand, _lastStreet, _lastPot, _lastFolded, _lastToAct;
        private TableState _lastState;
        private bool _sfxReady;

        private void Start()
        {
            _face = SpriteFactory.RoundedRect(100, 140, 16, Color.white, new Color(0.80f, 0.80f, 0.84f), 3);
            _back = SpriteFactory.RoundedRect(100, 140, 16, new Color(0.16f, 0.32f, 0.55f), new Color(0.85f, 0.88f, 0.95f), 6);

            _variantLabel = TextFactory.Create("Variant", null, Vector3.zero, 46, Color.white);
            _handLabel = TextFactory.Create("Hand", null, Vector3.zero, 28, new Color(0.78f, 0.85f, 0.78f));
            _potLabel = TextFactory.Create("Pot", null, Vector3.zero, 36, new Color(1f, 0.9f, 0.5f));
            _msgLabel = TextFactory.Create("Msg", null, Vector3.zero, 30, new Color(0.95f, 0.95f, 0.7f));

            _btnFold = MakeButton("FOLD", new Color(0.70f, 0.25f, 0.25f));
            _btnCall = MakeButton("CHECK", new Color(0.20f, 0.45f, 0.80f));
            _btnRaise = MakeButton("RAISE", new Color(0.20f, 0.60f, 0.32f));
            _btnDeal = MakeButton("DEAL", new Color(0.30f, 0.55f, 0.35f));

            _btnFold.Clicked += () => { if (_table.AwaitingHuman) { Sfx.Click(); _table.HumanAct(ActionType.Fold); AfterHuman(); } };
            _btnCall.Clicked += () => { if (_table.AwaitingHuman) { Sfx.Click(); var v = _table.GetHumanOptions(); _table.HumanAct(v.CanCheck ? ActionType.Check : ActionType.Call); AfterHuman(); } };
            _btnRaise.Clicked += () => { if (_table.AwaitingHuman) { Sfx.Click(); var v = _table.GetHumanOptions(); _table.HumanAct(v.CanRaise ? ActionType.Raise : (v.CanCheck ? ActionType.Check : ActionType.Call)); AfterHuman(); } };
            _btnDeal.Clicked += () => { if (_table.State == TableState.HandOver) { Sfx.Click(); _table.StartHand(); _timer = 0; Render(); } };

            Layout();
            Sfx.Init(gameObject);
            _music = GetComponent<MusicPlayer>();
            _table = new HorseTable(4); // You + 3 AI opponents
            _lastHand = 0; _lastStreet = 0; _lastPot = 0; _lastState = TableState.HandOver; _sfxReady = true;
            _table.StartHand();
            Render();
        }

        // Fits the table to the screen. Runs again when its shape changes: a browser
        // window is resized, or a phone is turned.
        private void Layout()
        {
            var cam = Camera.main;
            _aspect = cam.aspect;
            _hH = cam.orthographicSize;
            _hW = _hH * Mathf.Min(_aspect, 1.2f); // keep the seats together on wide screens

            _variantLabel.transform.position = new Vector3(0, _hH - 0.55f, 0);
            _handLabel.transform.position = new Vector3(0, _hH - 1.05f, 0);
            _potLabel.transform.position = new Vector3(0, 1.9f, 0);
            _msgLabel.transform.position = new Vector3(0, -_hH + 2.35f, 0);

            float scale = Mathf.Min(1f, _hW * 0.58f / 2.4f);
            float y = -_hH + 0.95f;
            Place(_btnFold, -_hW * 0.64f, y, scale);
            Place(_btnCall, 0, y, scale);
            Place(_btnRaise, _hW * 0.64f, y, scale);
            Place(_btnDeal, 0, y, Mathf.Min(1f, _hW * 0.8f / 2.4f));
        }

        private static void Place(TouchButton button, float x, float y, float scale)
        {
            button.transform.position = new Vector3(x, y, 0);
            button.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private TouchButton MakeButton(string label, Color color)
        {
            var go = new GameObject(label);
            var b = go.AddComponent<TouchButton>();
            b.Init(label, color);
            return b;
        }

        private void AfterHuman() { _timer = 0; Render(); }

        private void Update()
        {
            if (!Mathf.Approximately(Camera.main.aspect, _aspect)) { Layout(); Render(); }
            HandleTouch();

            if (_table.State == TableState.Running)
            {
                _timer += Time.deltaTime;
                if (_timer >= 0.7f) { _timer = 0; _table.StepOnce(); Render(); }
            }
            else if (_table.State == TableState.HandOver)
            {
                _timer += Time.deltaTime;
                if (_timer >= 4f) { _timer = 0; _table.StartHand(); Render(); }
            }
        }

        private void HandleTouch()
        {
            if (!Input.GetMouseButtonDown(0)) return;
            Vector3 w = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            var hit = Physics2D.OverlapPoint(new Vector2(w.x, w.y));
            if (hit != null)
            {
                var b = hit.GetComponent<TouchButton>();
                if (b != null) b.Press();
            }
        }

        // ---------------- rendering ----------------

        private void Render()
        {
            if (_dyn != null) Destroy(_dyn);
            _dyn = new GameObject("Table");

            var v = _table.Variant;
            _variantLabel.text = VariantInfo.Title(v);

            string letters = "";
            for (int i = 0; i < 5; i++)
            {
                char l = VariantInfo.Letter((Variant)i);
                letters += i == (int)v ? "[" + l + "]" : " " + l + " ";
            }
            _handLabel.text = "Hand " + _table.HandNo + "    " + letters;
            _potLabel.text = "POT  $" + _table.Pot;

            bool over = _table.State == TableState.HandOver;

            // Opponents across the top, evenly spread for whatever the count is.
            int nOpp = _table.Players.Length - 1;
            for (int k = 0; k < nOpp; k++)
            {
                int seat = k + 1;
                float x = nOpp == 1 ? 0f : Mathf.Lerp(-_hW * 0.6f, _hW * 0.6f, k / (float)(nOpp - 1));
                DrawSeat(seat, new Vector3(x, _hH - 2.4f, 0), 0.42f, true);
            }

            // Community board.
            if (VariantInfo.IsCommunity(v) && _table.Board.Count > 0)
            {
                var faces = new List<KeyValuePair<Card, bool>>();
                foreach (var c in _table.Board) faces.Add(new KeyValuePair<Card, bool>(c, true));
                DrawCardRow(faces, new Vector3(0, 0.55f, 0), 0.58f);
            }

            // Your seat.
            DrawSeat(0, new Vector3(0, -_hH + 3.6f, 0), 0.6f, false);

            if (over) _msgLabel.text = _table.Message;
            else if (_table.AwaitingHuman) _msgLabel.text = "Your move";
            else _msgLabel.text = _table.Players[_table.ToActSeat].Name + " to act";

            UpdateButtons();
            FireSfx();
            // A quiet hand reaches about 80 before the first bet; a raised one passes 200.
            _music.SetTension(over ? 0f : (_table.Pot - 80) / 140f);
        }

        // Plays the one sound that fits what changed since the last render.
        private void FireSfx()
        {
            int folded = 0;
            foreach (var p in _table.Players) if (p.Folded) folded++;
            bool over = _table.State == TableState.HandOver;

            if (_sfxReady)
            {
                var you = _table.Players[0];
                if (over && _lastState != TableState.HandOver)
                {
                    if (you.LastResultDelta > 0) Sfx.Win();
                    else if (you.Folded) Sfx.Chip(); // someone else rakes it in
                    else Sfx.Lose();
                }
                else if (over) { }
                else if (_table.HandNo != _lastHand || _table.Street != _lastStreet) Sfx.Deal();
                else if (_table.Pot > _lastPot) Sfx.Chip();
                else if (folded > _lastFolded) Sfx.Fold();
                else if (_table.ToActSeat != _lastToAct && _lastToAct >= 0 && _table.Players[_lastToAct].CanAct) Sfx.Check();
            }

            _lastHand = _table.HandNo;
            _lastStreet = _table.Street;
            _lastPot = _table.Pot;
            _lastFolded = folded;
            _lastToAct = _table.ToActSeat;
            _lastState = _table.State;
        }

        private void DrawSeat(int seat, Vector3 center, float cardScale, bool compact)
        {
            var p = _table.Players[seat];
            bool over = _table.State == TableState.HandOver;

            Color nameCol = p.Folded ? new Color(0.5f, 0.5f, 0.5f)
                : (seat == _table.ToActSeat && !over ? new Color(1f, 0.95f, 0.4f) : Color.white);
            var nm = TextFactory.Create("nm", _dyn.transform, center + new Vector3(0, compact ? 0.95f : 1.45f, 0), compact ? 26 : 32, nameCol);
            nm.text = p.Name + (p.Folded ? " (fold)" : "");

            string extra = "";
            if (over && p.LastResultDelta != 0) extra = "  (" + (p.LastResultDelta > 0 ? "+" : "") + p.LastResultDelta + ")";
            else if (p.StreetBet > 0) extra = "  bet " + p.StreetBet;
            var ch = TextFactory.Create("ch", _dyn.transform, center + new Vector3(0, compact ? 0.66f : 1.12f, 0), compact ? 22 : 26, new Color(1f, 0.92f, 0.6f));
            ch.text = "$" + p.Chips + extra;

            var faces = new List<KeyValuePair<Card, bool>>();
            foreach (var d in p.Down)
                faces.Add(new KeyValuePair<Card, bool>(d, p.IsHuman || (over && !p.Folded)));
            foreach (var u in p.Up)
                faces.Add(new KeyValuePair<Card, bool>(u, true));
            if (faces.Count > 0) DrawCardRow(faces, center, cardScale);
        }

        private void DrawCardRow(List<KeyValuePair<Card, bool>> cards, Vector3 center, float scale)
        {
            int n = cards.Count;
            float cw = 1.0f * scale;
            float step = cw * 1.12f;
            float startX = center.x - (step * n - (step - cw)) / 2f + cw / 2f;
            for (int k = 0; k < n; k++)
                SpawnCard(new Vector3(startX + step * k, center.y, 0), scale, cards[k].Value, cards[k].Key);
        }

        private void SpawnCard(Vector3 pos, float scale, bool faceUp, Card card)
        {
            var go = new GameObject("c");
            go.transform.SetParent(_dyn.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 3;
            if (faceUp)
            {
                sr.sprite = _face;
                var t = TextFactory.Create("t", go.transform, new Vector3(0, 0, -0.1f), 70, card.Color, TextAnchor.MiddleCenter, 0.08f);
                t.text = card.RankLabel + "\n" + card.SuitLabel;
            }
            else
            {
                sr.sprite = _back;
            }
        }

        private void UpdateButtons()
        {
            bool human = _table.AwaitingHuman;
            _btnFold.gameObject.SetActive(human);
            _btnCall.gameObject.SetActive(human);
            _btnDeal.gameObject.SetActive(_table.State == TableState.HandOver);

            if (human)
            {
                var v = _table.GetHumanOptions();
                _btnCall.SetLabel(v.CanCheck ? "CHECK" : "CALL " + v.CallAmount);
                if (v.CanRaise)
                {
                    _btnRaise.gameObject.SetActive(true);
                    _btnRaise.SetLabel((v.RaiseIsBet ? "BET " : "RAISE ") + v.RaiseAmount);
                }
                else _btnRaise.gameObject.SetActive(false);
            }
            else
            {
                _btnRaise.gameObject.SetActive(false);
            }
        }
    }
}
