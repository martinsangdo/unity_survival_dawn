using UnityEngine;

namespace Torchlight
{
    // One encounter per finale. A pooled enemy is only the body, never the victory flag.
    public sealed class BossFight
    {
        public const int Arrival = 60;
        enum Spell { Pack, Thorns, Tide, Volley, Shell, Quake, Drain, Mist, Charge, Bomb,
            Frost, Shatter, Burrow, Sand, Meteor, Eruption, Rally, Guard, Eclipse }
        sealed class Pattern
        {
            public readonly string name, combatRole, opening;
            public readonly Spell[] cycle;
            public Pattern(string name, string combatRole, string opening, params Spell[] cycle)
            {
                this.name = name;
                this.combatRole = combatRole;
                this.opening = opening;
                this.cycle = cycle;
            }
        }
        // Indexed by the boss art slot. The named opening recurs at the start of every cycle.
        static readonly Pattern[] patterns = {
            new("Briar Chief", "goblin", "Goblin call", Spell.Pack, Spell.Thorns),
            new("Tidecaller", "marksman", "High tide", Spell.Tide, Spell.Volley, Spell.Volley),
            new("Gilded Sentinel", "armored", "Golden shield", Spell.Shell, Spell.Quake),
            new("Mire Witch", "shaman", "Life siphon", Spell.Drain, Spell.Mist),
            new("Siege Marshal", "armored", "Siege charge", Spell.Charge, Spell.Bomb, Spell.Bomb),
            new("Frost Giant", "brute", "Deep freeze", Spell.Frost, Spell.Shatter),
            new("Sand Wyrm", "scout", "Tunnel strike", Spell.Burrow, Spell.Sand),
            new("Magma Titan", "brute", "Meteor shower", Spell.Meteor, Spell.Meteor, Spell.Eruption),
            new("Fallen King", "knight", "Royal guard", Spell.Guard, Spell.Rally, Spell.Quake),
            new("Lord of Shadows", "scout", "Eclipse", Spell.Eclipse, Spell.Drain, Spell.Burrow, Spell.Volley),
            new("Spearleaf Mantis", "scout", "Leaf blades", Spell.Thorns, Spell.Charge, Spell.Thorns),
            new("Prismwing Bat", "scout", "Prism spray", Spell.Volley, Spell.Drain, Spell.Volley),
            new("Mistveil Heron", "scout", "River fog", Spell.Mist, Spell.Tide, Spell.Thorns),
            new("Anchorclaw Crab", "armored", "Anchor slam", Spell.Quake, Spell.Shell, Spell.Tide),
            new("Boulderback Otter", "scout", "Rock slide", Spell.Bomb, Spell.Burrow, Spell.Tide),
            new("Goldpan Tortoise", "armored", "Gilt shell", Spell.Shell, Spell.Sand, Spell.Quake),
            new("Wickwing Moth", "scout", "Wick flare", Spell.Meteor, Spell.Mist, Spell.Drain),
            new("Coppercoil Centipede", "scout", "Coil ambush", Spell.Burrow, Spell.Quake, Spell.Charge),
            new("Millstone Eel", "scout", "Flood surge", Spell.Tide, Spell.Drain, Spell.Burrow),
            new("Tombstone Raven", "scout", "Grave call", Spell.Pack, Spell.Mist, Spell.Volley),
            new("Lanternjaw Toad", "shaman", "Soul gulp", Spell.Drain, Spell.Burrow, Spell.Mist),
            new("Bonehorn Ram", "brute", "Horn rush", Spell.Charge, Spell.Shatter, Spell.Sand),
            new("Walking Portcullis", "armored", "Gate guard", Spell.Guard, Spell.Shell, Spell.Charge),
            new("Galecrest Wolf", "scout", "Gale howl", Spell.Sand, Spell.Charge, Spell.Pack),
            new("Rimebranch Elk", "scout", "Rime snare", Spell.Frost, Spell.Charge, Spell.Thorns),
            new("Shardtusk Walrus", "brute", "Ice crush", Spell.Shatter, Spell.Tide, Spell.Frost),
            new("Saltplume Condor", "scout", "Salt spray", Spell.Volley, Spell.Sand, Spell.Burrow),
            new("Sunwheel Beetle", "armored", "Solar armor", Spell.Shell, Spell.Charge, Spell.Eruption),
            new("Mirrorfin Ray", "scout", "Mirror wave", Spell.Tide, Spell.Volley, Spell.Drain),
            new("Glasshook Scorpion", "scout", "Glass sting", Spell.Thorns, Spell.Sand, Spell.Burrow),
            new("Coalhide Boar", "brute", "Ember rush", Spell.Charge, Spell.Eruption, Spell.Bomb),
            new("Ashen Salamander", "scout", "Ash cloud", Spell.Mist, Spell.Meteor, Spell.Eruption),
            new("Furnaceback Rhino", "brute", "Furnace blast", Spell.Eruption, Spell.Charge, Spell.Shell),
            new("Siege Tower Spider", "armored", "Siege shells", Spell.Bomb, Spell.Guard, Spell.Volley),
            new("The Cracked Bell", "armored", "Death knell", Spell.Quake, Spell.Rally, Spell.Drain),
            new("Velvetfan Peacock", "scout", "Fan barrage", Spell.Volley, Spell.Mist, Spell.Rally),
            new("Gilded Sarcophagus", "knight", "Tomb wardens", Spell.Guard, Spell.Drain, Spell.Shell),
            new("Cloudborne Whale", "brute", "Cloudburst", Spell.Tide, Spell.Frost, Spell.Meteor),
            new("Starless Squid", "shaman", "Void siphon", Spell.Drain, Spell.Eclipse, Spell.Mist, Spell.Volley),
            new("Hollow Flamekeeper", "knight", "Dying light", Spell.Eclipse, Spell.Meteor, Spell.Guard, Spell.Eruption),
        };

        readonly GameManager game;
        readonly Pattern pattern;
        public readonly EnemyController body;
        public string Name => pattern.name;
        public bool Defeated { get; private set; }
        public bool Casting { get; private set; }
        public Vector2 Center { get; private set; }
        public float Radius { get; private set; }
        public float Shield { get; private set; }
        public float Sprint { get; private set; }
        public Color Tint => Shield > 0 ? Color.cyan : Color.white;
        public string Warning { get; private set; }
        int index;
        float timer = 2, castDuration;
        public float CastProgress => Casting ? 1 - timer / castDuration : 0;
        Spell spell;
        public static int IndexFor(int number) => NightData.BossIndex(number);
        public static string Title(int number) => patterns[IndexFor(number)].name;

        public static string Tip(int number) => Counter(patterns[IndexFor(number)].cycle[0]);

        static string Counter(Spell attack) => attack switch
        {
            Spell.Pack => "Intercept the goblins",
            Spell.Guard => "Intercept the guards",
            Spell.Rally => "Finish wounded enemies",
            Spell.Charge => "Guard the campfire",
            Spell.Shell => "Target other enemies for 3s",
            Spell.Tide or Spell.Sand => "Move inside the ring",
            Spell.Eclipse => "Move out and refuel",
            _ => "Move out of the ring"
        };

        public BossFight(GameManager g, EnemyController enemy, Vector2 position)
        {
            game = g;
            pattern = patterns[IndexFor(g.number)];
            body = enemy;
            body.type = 0;
            body.burn = 0;
            body.Init(g, pattern.combatRole, position, 180 + g.number * .45f);
            body.SetBossArt(CharacterArt.Boss(IndexFor(g.number)));
            body.transform.localScale = Vector3.one * 1.85f;
        }

        public void Kill()
        {
            Defeated = true;
            game.audioPlayer.Play(Cue.BossDefeat);
            Casting = false;
            game.hud.Notify(Name + " defeated! Protect the fire.");
        }

        // Lock the target before impact so repositioning a defender can dodge the cast.
        void Aim()
        {
            spell = pattern.cycle[index++ % pattern.cycle.Length];
            Center = Vector2.zero;
            float nearest = float.MaxValue;
            foreach (var u in game.allies)
            {
                if (!u.gameObject.activeSelf) continue;
                float d = (u.P - body.P).sqrMagnitude;
                if (d >= nearest) continue;
                nearest = d; Center = u.P;
            }
            Radius = spell switch
            {
                Spell.Pack or Spell.Shell or Spell.Charge or Spell.Guard or Spell.Rally => 0,
                Spell.Tide or Spell.Sand or Spell.Eclipse => 4,
                Spell.Quake or Spell.Shatter or Spell.Eruption => 3,
                Spell.Meteor or Spell.Bomb => 1.35f,
                _ => 2
            };
            if (spell == Spell.Tide || spell == Spell.Sand || spell == Spell.Eclipse) Center = Vector2.zero;
            if (spell == Spell.Quake || spell == Spell.Shatter || spell == Spell.Eruption) Center = body.P;
            string move = spell == pattern.cycle[0] ? pattern.opening : spell switch
            {
                Spell.Pack => "Goblin call",
                Spell.Guard => "Guards incoming",
                Spell.Rally => "Healing troops",
                Spell.Shell => "Shield",
                _ => spell.ToString()
            };
            Warning = move + " • " + Counter(spell);
            Casting = true;
            castDuration = timer = spell == Spell.Meteor || spell == Spell.Volley ? 1.1f : 1.8f;
        }

        public void Tick(float dt)
        {
            Shield -= dt; Sprint -= dt;
            timer -= dt;
            if (timer > 0) return;
            if (!Casting) { Aim(); return; }
            Casting = false;
            game.audioPlayer.Play(Cue.BossAttack);
            Resolve();
            timer = spell == Spell.Meteor || spell == Spell.Volley ? .65f :
                spell == Spell.Frost ? 1 : body.hp < body.MaxHealth * .5f ? 2 : 3.4f;
        }

        void Resolve()
        {
            switch (spell)
            {
                case Spell.Pack:
                case Spell.Guard:
                    for (int i = -1; i <= 1 && game.Count < 30; i += 2)
                    {
                        var ally = game.enemies.Take();
                        if (!ally) break;
                        var point = body.P + Vector2.right * i;
                        EnemyWaveSpawner.Spawn(ally, game, spell == Spell.Guard ? 4 : 0,
                            game.board.Open(point) ? point : body.P);
                    }
                    return;
                case Spell.Shell: Shield = 3; return;
                case Spell.Charge: Sprint = 3; return;
                case Spell.Rally:
                    foreach (var e in game.enemies.items)
                        if (e != body && e.gameObject.activeSelf && e.hp < e.MaxHealth &&
                            (e.P - body.P).sqrMagnitude < 36) game.Heal(e, 24);
                    return;
                case Spell.Burrow:
                    if (game.board.Open(Center)) body.transform.position = Center;
                    break;
                case Spell.Eclipse:
                    game.fuel -= 4;
                    break;
            }
            float damage = spell switch
            {
                Spell.Quake or Spell.Shatter or Spell.Eruption => 15,
                Spell.Bomb or Spell.Meteor => 12,
                Spell.Frost or Spell.Mist => 4,
                _ => 7
            };
            foreach (var u in game.allies)
            {
                if (!u.gameObject.activeSelf) continue;
                float d = (u.P - Center).sqrMagnitude;
                bool hit = spell == Spell.Tide || spell == Spell.Sand ? d >= Radius * Radius : d <= Radius * Radius;
                if (!hit) continue;
                if (spell == Spell.Volley) { game.Shoot(body.P, u, game.perk == 3 ? 4 : 8); continue; }
                if (spell == Spell.Frost || spell == Spell.Sand) u.slow = 4;
                if (spell == Spell.Drain && body.hp < body.MaxHealth) game.Heal(body, 5);
                u.Hurt(damage * (game.perk == 3 ? .5f : 1));
            }
            if (spell == Spell.Mist || spell == Spell.Eruption || spell == Spell.Bomb)
                foreach (var b in game.lights.items)
                    if (b.gameObject.activeSelf && ((Vector2)b.transform.position - Center).sqrMagnitude <= Radius * Radius)
                        b.hp -= 15;
            game.Finish(Center, true, .65f);
        }
    }
}
