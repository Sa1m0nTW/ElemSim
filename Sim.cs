using System;
using System.Collections.Generic;
using System.Globalization;

enum Act { LightningBolt, LavaBurst, FlameShock, WaitLava }

// Время везде в сотых долях секунды
record struct State(int Dot, int LvbCd, int FsCd);

static class Sim
{
    // ---- Константы (потом вынесем в настройки) ----
    const double PersonalMod = 1.06, DemonicPact = 0;
    const double CritPerPercent = 45.906;       // рейтинга за 1% крита
    const int Duration = 18000, Lag = 2;        // бой 180 с, задержка 20 мс

    static double lbHit, lvbCrit, lvbNormal, fsHit, fsTick, miss;
    static int lbCast, lvbCast, gcd, dotLen;

    // Формат: ES1;sp=3062;hit=358;crit=659;haste=598;int=882
    static bool TryParse(string line, Dictionary<string, double> stats)
    {
        var parts = line.Split(';');
        if (parts[0] != "ES1") return false;
        var found = new HashSet<string>();
        for (int i = 1; i < parts.Length; i++)
        {
            var kv = parts[i].Split('=');
            if (kv.Length != 2 || !stats.ContainsKey(kv[0]) ||
                !double.TryParse(kv[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
                return false;
            stats[kv[0]] = v;
            found.Add(kv[0]);
        }
        return found.Count == stats.Count;
    }

    // Урон тиков за промежуток time при остатке шока dot (всего 6 тиков)
    static double Ticks(int dot, int time)
    {
        double sum = 0;
        for (int k = 0; k < 6; k++)
        {
            double left = dotLen * k / 6.0;
            if (left < dot && left >= dot - time) sum += fsTick;
        }
        return sum;
    }

    static State Next(State s, Act act, int time, bool applied)
    {
        int dot = applied ? dotLen : s.Dot;
        return new State(
            Math.Max(0, dot - time),
            act == Act.LavaBurst ? 800 - Lag : Math.Max(0, s.LvbCd - time),
            act == Act.FlameShock ? 600 - time : Math.Max(0, s.FsCd - time));
    }

    // line: ES1;sp=..;hit=..;crit=..;haste=..;int=..
    public static double Dps(string line)
    {
        var stats = new Dictionary<string, double>
            { ["sp"] = 0, ["hit"] = 0, ["crit"] = 0, ["haste"] = 0, ["int"] = 0 };
        if (!TryParse(line, stats)) throw new FormatException("Не читается строка статов.");

        double sp = stats["sp"] + DemonicPact;
        double haste = stats["haste"];
        double baseCrit = 2.2 + stats["int"] / 166.667;          // без баффов
        double crit = baseCrit + stats["crit"] / CritPerPercent;

        // Все рейдовые баффы включены
        crit = Math.Min(100, crit + 5 + 3 + 5 + 1.18) / 100;
        double speed = (1 + haste / 32.79 / 100) * 1.05 * 1.03;
        double mod = PersonalMod * 1.13 * 1.03 * (1 - 0.0305);   // с учётом резиста
        miss = Math.Max(0, 17 - stats["hit"] / 26.232 - 3) / 100;

        double critAvg = 1 + 0.5 * crit;
        lbHit = (765 + 0.7143 * sp) * mod * critAvg * (1 - miss);
        lvbNormal = (1355 + 0.5714 * sp) * mod * critAvg * (1 - miss);
        lvbCrit = (1355 + 0.5714 * sp) * mod * 1.5 * (1 - miss);
        fsHit = (500 + 0.213 * sp) * mod * critAvg;
        fsTick = (139 + 0.099 * sp) * mod * critAvg;

        lbCast = (int)Math.Round(Math.Max(100, 250 / speed));
        lvbCast = (int)Math.Round(Math.Max(100, 200 / speed));
        gcd = (int)Math.Round(Math.Max(100, 150 / speed));
        dotLen = (int)Math.Round(1800 / speed);

        return Solve() / (Duration / 100.0);
    }

    // Точный перебор: для каждого момента боя и каждой ситуации выбирается
    // действие с наибольшим ожидаемым уроном до конца боя
    static double Solve()
    {
        // 1. Все достижимые ситуации и переходы между ними
        var ids = new Dictionary<State, int>();
        var states = new List<State>();
        int Id(State s)
        {
            if (!ids.TryGetValue(s, out int i)) { ids[s] = i = states.Count; states.Add(s); }
            return i;
        }

        var table = new List<List<(Act act, int time, int ok, int fail)>>();
        Id(default);
        for (int i = 0; i < states.Count; i++)
        {
            var s = states[i];
            var row = new List<(Act, int, int, int)>();
            void Add(Act a, int time)
            {
                if (a == Act.FlameShock)
                    row.Add((a, time, Id(Next(s, a, time, true)), Id(Next(s, a, time, false))));
                else
                    row.Add((a, time, Id(Next(s, a, time, false)), 0));
            }
            Add(Act.LightningBolt, lbCast + Lag);
            if (s.LvbCd == 0) Add(Act.LavaBurst, lvbCast + Lag);
            else Add(Act.WaitLava, s.LvbCd);
            if (s.FsCd == 0) Add(Act.FlameShock, gcd + Lag);
            table.Add(row);
        }

        // 2. Считаем с конца боя к началу: best[t, s] = урон за оставшееся время t
        var best = new double[Duration + 1][];
        for (int t = 0; t <= Duration; t++)
        {
            best[t] = new double[states.Count];
            if (t == 0) continue;
            for (int i = 0; i < states.Count; i++)
            {
                var s = states[i];
                double top = 0;
                foreach (var (act, time, ok, fail) in table[i])
                {
                    bool fits = time <= t;
                    double After(int id) => fits ? best[t - time][id] : 0;
                    double value;
                    if (act == Act.FlameShock)
                    {
                        int span = Math.Min(time, t);
                        value = (1 - miss) * (fsHit + Ticks(dotLen, span) + After(ok))
                              + miss * (Ticks(s.Dot, span) + After(fail));
                    }
                    else
                    {
                        value = Ticks(s.Dot, Math.Min(time, t)) + After(ok);
                        if (fits && act == Act.LightningBolt) value += lbHit;
                        // крит лавы: шок ещё висит в момент завершения каста
                        if (fits && act == Act.LavaBurst)
                            value += s.Dot > lvbCast ? lvbCrit : lvbNormal;
                    }
                    top = Math.Max(top, value);
                }
                best[t][i] = top;
            }
        }
        return best[Duration][0];
    }
}
