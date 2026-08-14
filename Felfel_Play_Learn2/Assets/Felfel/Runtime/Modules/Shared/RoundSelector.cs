using System.Collections.Generic;
using UnityEngine;
using Felfel.Data;

namespace Felfel.Modules.Shared
{
    /// <summary>
    /// Picks the rounds for one session out of a band's bank.
    ///
    /// The rules here are the anti-pattern rules from the product contract, and they exist
    /// because a four-year-old will happily learn the wrong lesson: if the answer is on the
    /// right three times running, they stop looking at the question. So:
    ///
    ///   - no identical target/type/distractor combination twice in one session,
    ///   - correct side is randomized per round and never lands on the same side three times
    ///     in a row (enforced with TwoChoiceRound.ForbiddenCorrectSide),
    ///   - a Discover-band distractor must be an item not currently visible; practice rounds
    ///     may reuse a visible one.
    ///
    /// Selection is shuffle-without-replacement so a short bank still produces a varied session
    /// rather than repeating one round.
    /// </summary>
    public static class RoundSelector
    {
        /// <summary>Signature used to detect a repeated round within one session.</summary>
        private static string Signature(NumberRound r)
        {
            return (int)r.promptType + ":" + r.targetValue + ":" + r.distractorValue + ":" + (int)r.objectFamily;
        }

        private static string Signature(ShapeRound r)
        {
            return (int)r.promptType + ":" + (int)r.targetShape + ":" + (int)r.distractorShape + ":" + (r.useOutline ? 1 : 0);
        }

        public static List<NumberRound> BuildNumberSession(NumberRoundBank bank, int count)
        {
            List<NumberRound> result = new List<NumberRound>(count);
            if (bank == null || bank.rounds.Count == 0) return result;

            List<NumberRound> pool = new List<NumberRound>(bank.rounds);
            Shuffle(pool);

            HashSet<string> used = new HashSet<string>();
            for (int i = 0; i < pool.Count && result.Count < count; i++)
            {
                NumberRound r = pool[i];
                if (r == null) continue;
                if (!used.Add(Signature(r))) continue;
                result.Add(r);
            }

            // Bank smaller than the session: reuse, but never place a repeat back to back.
            int guard = 0;
            while (result.Count < count && pool.Count > 0 && guard < count * 8)
            {
                guard++;
                NumberRound r = pool[UnityEngine.Random.Range(0, pool.Count)];
                if (r == null) continue;
                if (result.Count > 0 && Signature(result[result.Count - 1]) == Signature(r)) continue;
                result.Add(r);
            }
            return result;
        }

        public static List<ShapeRound> BuildShapeSession(ShapeRoundBank bank, int count)
        {
            List<ShapeRound> result = new List<ShapeRound>(count);
            if (bank == null || bank.rounds.Count == 0) return result;

            List<ShapeRound> pool = new List<ShapeRound>(bank.rounds);
            Shuffle(pool);

            HashSet<string> used = new HashSet<string>();
            for (int i = 0; i < pool.Count && result.Count < count; i++)
            {
                ShapeRound r = pool[i];
                if (r == null) continue;
                if (!used.Add(Signature(r))) continue;
                result.Add(r);
            }

            int guard = 0;
            while (result.Count < count && pool.Count > 0 && guard < count * 8)
            {
                guard++;
                ShapeRound r = pool[UnityEngine.Random.Range(0, pool.Count)];
                if (r == null) continue;
                if (result.Count > 0 && Signature(result[result.Count - 1]) == Signature(r)) continue;
                result.Add(r);
            }
            return result;
        }

        /// <summary>
        /// Choose which side holds the correct answer, honouring the "never three in a row"
        /// rule. <paramref name="forbidden"/> comes from the round engine's own history.
        /// </summary>
        public static Input.ChoiceSide PickCorrectSide(Input.ChoiceSide forbidden)
        {
            if (forbidden == Input.ChoiceSide.Left) return Input.ChoiceSide.Right;
            if (forbidden == Input.ChoiceSide.Right) return Input.ChoiceSide.Left;
            return UnityEngine.Random.value < 0.5f ? Input.ChoiceSide.Left : Input.ChoiceSide.Right;
        }

        private static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
