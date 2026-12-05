using System;
using System.Collections.Generic;
using UnityEngine;

namespace TypingHero
{
    [DisallowMultipleComponent]
    public sealed class CombatEngine : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float startingDistance = 8f;

        public bool Running { get; private set; }
        public event Action<bool> BattleEnded;

        private sealed class Unit
        {
            public CharacterController hero;
            public EnemyDefinition enemy;
            public bool player;
            public float x, hp, mp, attackTimer, shield, shieldTime, tauntTime;
            public Unit forcedTarget;

            public readonly List<Buff> buffs = new List<Buff>();
            public readonly Dictionary<SkillData, float> readyAt =
                new Dictionary<SkillData, float>();

            public StatBlock bonus;
            public bool Alive => player ? hero != null && hero.IsAlive : hp > 0f;
            public StatBlock Stats => player ? hero.Stats : enemy.stats + bonus;
            public float MaxHP => player ? hero.MaxHP : Mathf.Max(1f, 50f + Stats.VIT * 10f);
            public float MaxMP => player ? hero.MaxMP : Mathf.Max(0f, 10f + Stats.INT * 5f);
            public float HP => player ? hero.HP : hp;
            public float MP => player ? hero.MP : mp;
            public float Range => player ? hero.AttackRange : Mathf.Max(0.1f, enemy.attackRange);
            public float Speed => player ? hero.MoveSpeed : enemy.moveSpeed;
            public int Slots => player ? hero.SkillSlotCount : (enemy.skills?.Length ?? 0);
            public SkillData Skill(int i) => player ? hero.GetSkill(i) : enemy.skills[i];
        }

        private sealed class Buff
        {
            public Unit source;
            public SkillData skill;
            public float remaining;
        }

        private readonly List<Unit> players = new List<Unit>();
        private readonly List<Unit> enemies = new List<Unit>();
        private DungeonWave[] waves;
        private int waveIndex;
        private float clock;

        public static bool CanStart(CharacterController[] party, DungeonWave[] stages)
        {
            if (party == null || party.Length == 0 || party.Length > PartyManager.MaxMembers ||
                stages == null || stages.Length == 0) return false;

            var unique = new HashSet<CharacterController>();
            foreach (var hero in party)
                if (hero == null || !unique.Add(hero)) return false;

            foreach (var stage in stages)
            {
                if (stage?.enemies == null || stage.enemies.Length == 0) return false;
                foreach (var enemy in stage.enemies)
                    if (enemy == null) return false;
            }
            return true;
        }

        public bool TryStart(CharacterController[] party, DungeonWave[] stages)
        {
            if (!isActiveAndEnabled || Running || !CanStart(party, stages)) return false;

            Running = true;
            waves = stages;
            waveIndex = 0;
            clock = 0f;
            players.Clear();

            foreach (var hero in party)
            {
                players.Add(new Unit { player = true, hero = hero });
                hero.ResetForBattle();
                if (!Running) return false;
            }

            SpawnWave();
            return true;
        }

        private void SpawnWave()
        {
            enemies.Clear();
            foreach (var ally in players)
            {
                ally.x = 0f;
                ally.forcedTarget = null;
                ally.tauntTime = 0f;
            }

            foreach (var definition in waves[waveIndex].enemies)
            {
                var unit = new Unit { enemy = definition, x = startingDistance };
                unit.hp = unit.MaxHP;
                unit.mp = unit.MaxMP;
                enemies.Add(unit);
            }
        }

        private void Update()
        {
            if (!Running) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            clock += dt;

            for (int i = 0; Running && i < players.Count; i++) Tick(players[i], dt);
            for (int i = 0; Running && i < enemies.Count; i++) Tick(enemies[i], dt);
            if (!Running) return;

            if (!players.Exists(u => u.Alive)) Finish(false);
            else if (!enemies.Exists(u => u.Alive))
            {
                if (++waveIndex >= waves.Length) Finish(true);
                else SpawnWave();
            }
        }

        private void Tick(Unit u, float dt)
        {
            if (!u.Alive) return;

            bool changed = false;
            for (int i = u.buffs.Count - 1; i >= 0; i--)
            {
                u.buffs[i].remaining -= dt;
                if (u.buffs[i].remaining > 0f) continue;
                u.buffs.RemoveAt(i);
                changed = true;
            }
            if (changed) ApplyBuffs(u);

            u.attackTimer -= dt;
            u.tauntTime -= dt;
            u.shieldTime -= dt;
            if (u.shieldTime <= 0f) u.shield = 0f;

            if (u.player) u.hero.RegenerateMana(dt);
            else u.mp = Mathf.Min(u.MaxMP, u.mp + Mathf.Max(0f, u.Stats.SPR) * 0.2f * dt);

            if (!Running) return;
            var allies = u.player ? players : enemies;
            var foes = u.player ? enemies : players;
            Unit focus = u.tauntTime > 0f && u.forcedTarget != null && u.forcedTarget.Alive
                ? u.forcedTarget : Closest(u, foes);
            if (focus == null) return;

            // First usable slot wins. Cooldowns are per caster, not per asset.
            for (int i = 0; i < u.Slots; i++)
            {
                SkillData skill = u.Skill(i);
                if (skill == null || skill.manaCost > u.MP ||
                    (u.readyAt.TryGetValue(skill, out float ready) && clock < ready))
                    continue;

                if (TryCast(u, skill, focus, allies, foes)) return;
            }

            if (Mathf.Abs(focus.x - u.x) > u.Range)
            {
                u.x = Mathf.MoveTowards(u.x, focus.x, Mathf.Max(0f, u.Speed) * dt);
                return;
            }

            if (u.attackTimer > 0f) return;
            Damage(focus, Mathf.Max(1f, u.Stats.STR * 1.5f), false);
            float interval = u.player ? 1f : u.enemy.attackInterval;
            u.attackTimer = Mathf.Max(0.1f, interval / (1f + Mathf.Max(0f, u.Stats.DEX) * 0.01f));
        }

        private static Unit Closest(Unit source, List<Unit> group)
        {
            Unit result = null;
            float best = float.PositiveInfinity;
            foreach (var target in group)
            {
                if (!target.Alive) continue;
                float distance = Mathf.Abs(source.x - target.x);
                if (distance >= best) continue;
                best = distance;
                result = target;
            }
            return result;
        }

        private bool TryCast(Unit caster, SkillData skill, Unit focus,
            List<Unit> allies, List<Unit> foes)
        {
            float range = skill.ResolveRange(caster.Range);
            float power = skill.EvaluatePower(caster.Stats);
            var targets = new List<Unit>();

            bool Eligible(Unit t)
            {
                if (!t.Alive || Mathf.Abs(t.x - caster.x) > range) return false;
                switch (skill.skillType)
                {
                    case SkillType.Healing: return power > 0f && t.HP < t.MaxHP;
                    case SkillType.Shield:  return power > t.shield && skill.durationSeconds > 0f;
                    case SkillType.Buff:    return skill.durationSeconds > 0f &&
                        !t.buffs.Exists(b => b.source == caster && b.skill == skill);
                    case SkillType.Taunt:   return t.player != caster.player &&
                        skill.durationSeconds > 0f &&
                        (t.forcedTarget != caster || t.tauntTime <= 0f);
                    default: return power > 0f;
                }
            }

            switch (skill.targetType)
            {
                case TargetType.Self:
                    if (Eligible(caster)) targets.Add(caster);
                    break;
                case TargetType.Enemy:
                    if (Eligible(focus)) targets.Add(focus);
                    break;
                case TargetType.Ally:
                    Unit best = null;
                    foreach (var ally in allies)
                        if (Eligible(ally) && (best == null ||
                            ally.HP / ally.MaxHP < best.HP / best.MaxHP))
                            best = ally;
                    if (best != null) targets.Add(best);
                    break;
                case TargetType.AllAllies:
                case TargetType.AllEnemies:
                    foreach (var t in skill.targetType == TargetType.AllAllies ? allies : foes)
                        if (Eligible(t)) targets.Add(t);
                    break;
            }

            if (targets.Count == 0) return false;
            if (caster.player)
            {
                if (!caster.hero.TrySpendMana(skill.manaCost)) return false;
            }
            else caster.mp -= skill.manaCost;

            caster.readyAt[skill] = clock + Mathf.Max(0.05f, skill.cooldownSeconds);

            foreach (var t in targets)
            {
                if (!Running) break;
                switch (skill.skillType)
                {
                    case SkillType.Physical:
                    case SkillType.Magic:
                        Damage(t, power, skill.skillType == SkillType.Magic);
                        break;
                    case SkillType.Healing:
                        if (t.player) t.hero.Heal(power);
                        else t.hp = Mathf.Min(t.MaxHP, t.hp + power);
                        break;
                    case SkillType.Shield:
                        t.shield = power;
                        t.shieldTime = skill.durationSeconds;
                        break;
                    case SkillType.Taunt:
                        t.forcedTarget = caster;
                        t.tauntTime = skill.durationSeconds;
                        break;
                    case SkillType.Buff:
                        t.buffs.Add(new Buff {
                            source = caster, skill = skill, remaining = skill.durationSeconds
                        });
                        ApplyBuffs(t);
                        break;
                }
            }
            return true;
        }

        private static void ApplyBuffs(Unit u)
        {
            StatBlock sum = default(StatBlock);
            foreach (var buff in u.buffs) sum += buff.skill.buffStats;
            u.bonus = sum;
            if (u.player) u.hero.SetCombatBonus(sum);
            else
            {
                u.hp = Mathf.Min(u.hp, u.MaxHP);
                u.mp = Mathf.Min(u.mp, u.MaxMP);
            }
        }

        private static void Damage(Unit target, float raw, bool magic)
        {
            float defense = magic ? target.Stats.SPR : target.Stats.VIT;
            float damage = raw * 100f / (100f + Mathf.Max(0f, defense));
            float absorbed = Mathf.Min(target.shield, damage);
            target.shield -= absorbed;
            damage -= absorbed;
            if (target.player) target.hero.TakeDamage(damage);
            else target.hp = Mathf.Max(0f, target.hp - damage);
        }

        public void Cancel()
        {
            if (Running) Finish(false);
        }

        private void OnDisable() => Cancel();

        private void Finish(bool won)
        {
            Running = false;
            var previous = players.ToArray();
            players.Clear();
            enemies.Clear();
            waves = null;

            foreach (var u in previous)
                if (u.hero != null) u.hero.SetCombatBonus(default(StatBlock));

            BattleEnded?.Invoke(won);
        }
    }
}
