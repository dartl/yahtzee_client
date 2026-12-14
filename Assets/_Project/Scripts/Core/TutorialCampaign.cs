using UnityEngine;
using Yahtzee.Localization;

namespace Yahtzee.Core
{
    public sealed class TutorialStep
    {
        private readonly string _titleKey;
        private readonly string _hintKey;
        private readonly string _holdHintKey;

        public TutorialStep(
            string titleKey,
            string hintKey,
            string holdHintKey,
            YahtzeeCategory category,
            params int[][] rolls)
        {
            _titleKey = titleKey;
            _hintKey = hintKey;
            _holdHintKey = holdHintKey;
            Category = category;
            Rolls = rolls;
        }

        public string Title => GameText.Get(_titleKey);
        public string Hint => GameText.Get(_hintKey);
        public string HoldHint => GameText.Get(_holdHintKey);
        public YahtzeeCategory Category { get; }
        public int[][] Rolls { get; }
    }

    public static class TutorialCampaign
    {
        public const string PrefKey = "yahtzee.onboarding.tips.v1";

        public static bool Pending { get; private set; }

        public static readonly TutorialStep[] Steps =
        {
            new TutorialStep(
                "ui.tutorial.step_upper_title",
                "ui.tutorial.step_upper_hint",
                "ui.tutorial.step_upper_hold",
                YahtzeeCategory.Ones,
                new[] { 1, 1, 3, 4, 5 },
                new[] { 1, 1, 1, 2, 6 }),
            new TutorialStep(
                "ui.categories.three_of_a_kind",
                "ui.tutorial.step_tok_hint",
                "ui.tutorial.step_tok_hold",
                YahtzeeCategory.ThreeOfAKind,
                new[] { 2, 2, 5, 6, 3 },
                new[] { 2, 2, 2, 4, 1 }),
            new TutorialStep(
                "ui.categories.four_of_a_kind",
                "ui.tutorial.step_4oak_hint",
                "ui.tutorial.step_4oak_hold",
                YahtzeeCategory.FourOfAKind,
                new[] { 4, 4, 4, 2, 6 },
                new[] { 4, 4, 4, 4, 5 }),
            new TutorialStep(
                "ui.categories.full_house",
                "ui.tutorial.step_fh_hint",
                "ui.tutorial.step_fh_hold",
                YahtzeeCategory.FullHouse,
                new[] { 3, 3, 5, 2, 6 },
                new[] { 3, 3, 3, 5, 5 }),
            new TutorialStep(
                "ui.categories.small_straight",
                "ui.tutorial.step_ss_hint",
                "ui.tutorial.step_ss_hold",
                YahtzeeCategory.SmallStraight,
                new[] { 1, 2, 3, 6, 5 },
                new[] { 1, 2, 3, 4, 6 }),
            new TutorialStep(
                "ui.categories.large_straight",
                "ui.tutorial.step_ls_hint",
                "ui.tutorial.step_ls_hold",
                YahtzeeCategory.LargeStraight,
                new[] { 1, 2, 3, 4, 6 },
                new[] { 1, 2, 3, 4, 5 }),
            new TutorialStep(
                "ui.categories.chance",
                "ui.tutorial.step_chance_hint",
                "ui.tutorial.step_chance_hold",
                YahtzeeCategory.Chance,
                new[] { 6, 5, 2, 1, 3 },
                new[] { 6, 5, 6, 4, 3 }),
            new TutorialStep(
                "ui.categories.yahtzee",
                "ui.tutorial.step_yahtzee_hint",
                "ui.tutorial.step_yahtzee_hold",
                YahtzeeCategory.Yahtzee,
                new[] { 6, 6, 6, 2, 4 },
                new[] { 6, 6, 6, 6, 1 },
                new[] { 6, 6, 6, 6, 6 }),
        };

        public static bool HasSeen => PlayerPrefs.GetInt(PrefKey, 0) != 0;

        public static void Prepare()
        {
            Pending = true;
        }

        public static void ConsumePending()
        {
            Pending = false;
        }

        public static void MarkSeen()
        {
            PlayerPrefs.SetInt(PrefKey, 1);
            PlayerPrefs.Save();
        }

        public static string CategoryTitle(YahtzeeCategory category)
        {
            switch (category)
            {
                case YahtzeeCategory.Ones: return GameText.Get("ui.categories.ones");
                case YahtzeeCategory.Twos: return GameText.Get("ui.categories.twos");
                case YahtzeeCategory.Threes: return GameText.Get("ui.categories.threes");
                case YahtzeeCategory.Fours: return GameText.Get("ui.categories.fours");
                case YahtzeeCategory.Fives: return GameText.Get("ui.categories.fives");
                case YahtzeeCategory.Sixes: return GameText.Get("ui.categories.sixes");
                case YahtzeeCategory.ThreeOfAKind: return GameText.Get("ui.categories.three_of_a_kind");
                case YahtzeeCategory.FourOfAKind: return GameText.Get("ui.categories.four_of_a_kind");
                case YahtzeeCategory.FullHouse: return GameText.Get("ui.categories.full_house");
                case YahtzeeCategory.SmallStraight: return GameText.Get("ui.categories.small_straight");
                case YahtzeeCategory.LargeStraight: return GameText.Get("ui.categories.large_straight");
                case YahtzeeCategory.Yahtzee: return GameText.Get("ui.categories.yahtzee");
                case YahtzeeCategory.Chance: return GameText.Get("ui.categories.chance");
                default: return category.ToString();
            }
        }

        public static string ScoreHint(TutorialStep step)
        {
            return GameText.Format("ui.tutorial.score_hint", CategoryTitle(step.Category));
        }
    }
}
