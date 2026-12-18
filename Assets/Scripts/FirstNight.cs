using UnityEngine;

namespace Torchlight
{
    public sealed class FirstNight
    {
        public enum Step { Off, Goal, Tree, Delivery, Refuel, Archer, Fight }
        public Step Current { get; private set; }
        public bool Active => Current != Step.Off;
        public bool Paused => Active && Current != Step.Delivery && Current != Step.Fight;
        public SpriteRenderer Tree { get; private set; }
        readonly GameManager game;
        int initialWood, initialGold;
        public FirstNight(GameManager manager) { game = manager; }
        public void Start()
        {
            Current = Step.Goal;
            initialWood = game.wood;
            Tree = game.ClosestTree(Vector2.up * 3, true);
            if (!Tree) Tree = game.ClosestTree(Vector2.zero);
        }
        public void Skip() { Current = Step.Off; Tree = null; }
        public void Next()
        {
            if (Current == Step.Goal) Current = Step.Tree;
        }
        public void Ordered() { if (Current == Step.Tree) Current = Step.Delivery; }
        public void Fueled() { if (Current == Step.Refuel) Current = Step.Archer; }
        public void Recruited()
        {
            if (Current != Step.Archer) return;
            initialGold = game.gold;
            Current = Step.Fight;
        }
        public void Observe()
        {
            if (Current == Step.Delivery && game.wood > initialWood) Current = Step.Refuel;
            if (Current == Step.Fight && (game.gold > initialGold || game.night.seconds - game.remaining >= 32))
            {
                Skip();
                game.audioPlayer.Play(Cue.GuideDone);
                game.hud.Notify("You're in command!");
            }
        }
        public string Tip()
        {
            switch (Current)
            {
                case Step.Goal: return "1/5   Keep the flame alive until 00:00";
                case Step.Tree: return "2/5   Tap the marked tree";
                case Step.Delivery: return "2/5   Pawns bring wood home";
                case Step.Refuel: return "3/5   Tap the flame to refuel";
                case Step.Archer: return "4/5   Recruit an archer";
                case Step.Fight: return "5/5   Defenders fight automatically";
                default: return "";
            }
        }
    }
}
