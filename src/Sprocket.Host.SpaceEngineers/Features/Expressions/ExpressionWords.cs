using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Lumel.Text;

namespace Sprocket.Host.SpaceEngineers.Features.Expressions
{
    /// <summary>The words the expression builder shows: its calculations' symbols and tips, its kinds of value, and the kinds a value can be.</summary>
    public static class ExpressionWords
    {
        /// <summary>The language's name for a value of <paramref name="kind" />, or null where no setting type matches it.</summary>
        public static string TypeWord(ValueKind kind)
        {
            switch (kind)
            {
                case ValueKind.Flag: return "flag";
                case ValueKind.Integer: return "integer";
                case ValueKind.Real: return "real";
                case ValueKind.Text: return "text";
                case ValueKind.Duration: return "duration";
            }

            return null;
        }

        /// <summary>
        /// How a player reads the type <paramref name="type" />, in <paramref name="texts" />: a type the language names in its
        /// words, a state type by its own name, a host's type of choices by its word.
        /// </summary>
        public static string KindSaid(Texts texts, string type)
        {
            switch (type)
            {
                case "flag": return texts.StateFlag;
                case "integer": return texts.SettingKindInteger;
                case "real": return texts.SettingKindReal;
                case "duration": return texts.SettingKindDuration;
                case "text": return texts.SettingKindText;
            }

            return HostTypeWords.Is(type) ? HostTypeWords.Said(texts, type) : type;
        }

        /// <summary>What a value of the type the language names <paramref name="type" /> is, as a sentence says it: "a whole number", "text".</summary>
        public static string KindIs(Texts texts, string type)
        {
            switch (type)
            {
                case "flag": return texts.ExpressionIsFlag;
                case "integer": return texts.ExpressionIsInteger;
                case "real": return texts.ExpressionIsReal;
                case "duration": return texts.ExpressionIsDuration;
                case "text": return texts.ExpressionIsText;
            }

            return Template.Fill(texts.ExpressionIsChoice, "type", type);
        }

        /// <summary>What a place holding the type the language names <paramref name="type" /> can hold, as a sentence says it: "whole numbers", "text".</summary>
        public static string KindsHeld(Texts texts, string type)
        {
            switch (type)
            {
                case "flag": return texts.ExpressionHoldsFlag;
                case "integer": return texts.ExpressionHoldsInteger;
                case "real": return texts.ExpressionHoldsReal;
                case "duration": return texts.ExpressionHoldsDuration;
                case "text": return texts.ExpressionHoldsText;
            }

            return Template.Fill(texts.ExpressionHoldsChoice, "type", type);
        }

        /// <summary>What a box of <paramref name="kind" /> and its piece in the tray are written with.</summary>
        public static string Symbol(Texts texts, JoinKind kind)
        {
            switch (kind)
            {
                case JoinKind.Add: return "+";
                case JoinKind.Subtract: return "-";
                case JoinKind.Multiply: return "×";
                case JoinKind.Divide: return "÷";
                case JoinKind.Negate: return "-x";
                case JoinKind.Lowest: return texts.ExpressionLowest;
                case JoinKind.Highest: return texts.ExpressionHighest;
                case JoinKind.Rounded: return texts.ExpressionRounded;
                case JoinKind.WithoutSign: return texts.ExpressionWithoutSign;
                case JoinKind.Clamped: return texts.ExpressionClamped;
                case JoinKind.SignOf: return texts.ExpressionSignOf;
                case JoinKind.RoundedDown: return texts.ExpressionRoundedDown;
                case JoinKind.RoundedUp: return texts.ExpressionRoundedUp;
                case JoinKind.SquareRoot: return texts.ExpressionSquareRoot;
                case JoinKind.Power: return texts.ExpressionPower;
                case JoinKind.Exponential: return texts.ExpressionExponential;
                case JoinKind.NaturalLogarithm: return texts.ExpressionNaturalLogarithm;
                case JoinKind.CommonLogarithm: return texts.ExpressionCommonLogarithm;
                case JoinKind.Sine: return texts.ExpressionSine;
                case JoinKind.Cosine: return texts.ExpressionCosine;
                case JoinKind.Tangent: return texts.ExpressionTangent;
                case JoinKind.ArcSine: return texts.ExpressionArcSine;
                case JoinKind.ArcCosine: return texts.ExpressionArcCosine;
                case JoinKind.ArcTangent: return texts.ExpressionArcTangent;
                case JoinKind.ArcTangentOfPoint: return texts.ExpressionArcTangentOfPoint;
                case JoinKind.Formatted: return texts.ExpressionFormatted;
                case JoinKind.Not: return Framework.Language.Reading.ExpressionWords.Not;
                case JoinKind.And: return Framework.Language.Reading.ExpressionWords.And;
                case JoinKind.Or: return Framework.Language.Reading.ExpressionWords.Or;
                default: return ComparisonQuestion.Said(JoinKinds.RelationOf(kind));
            }
        }

        /// <summary>The tip of the tray's piece for the calculation <paramref name="kind" />.</summary>
        public static string About(Texts texts, JoinKind kind)
        {
            var codex = texts.Codex;
            switch (kind)
            {
                case JoinKind.Add: return codex.ExpressionAddAbout;
                case JoinKind.Subtract: return codex.ExpressionSubtractAbout;
                case JoinKind.Multiply: return codex.ExpressionMultiplyAbout;
                case JoinKind.Divide: return codex.ExpressionDivideAbout;
                case JoinKind.Negate: return codex.ExpressionNegateAbout;
                case JoinKind.Lowest: return codex.ExpressionLowestAbout;
                case JoinKind.Highest: return codex.ExpressionHighestAbout;
                case JoinKind.Rounded: return codex.ExpressionRoundedAbout;
                case JoinKind.WithoutSign: return codex.ExpressionWithoutSignAbout;
                case JoinKind.Clamped: return codex.ExpressionClampedAbout;
                case JoinKind.SignOf: return codex.ExpressionSignOfAbout;
                case JoinKind.RoundedDown: return codex.ExpressionRoundedDownAbout;
                case JoinKind.RoundedUp: return codex.ExpressionRoundedUpAbout;
                case JoinKind.SquareRoot: return codex.ExpressionSquareRootAbout;
                case JoinKind.Power: return codex.ExpressionPowerAbout;
                case JoinKind.Exponential: return codex.ExpressionExponentialAbout;
                case JoinKind.NaturalLogarithm: return codex.ExpressionNaturalLogarithmAbout;
                case JoinKind.CommonLogarithm: return codex.ExpressionCommonLogarithmAbout;
                case JoinKind.Sine: return codex.ExpressionSineAbout;
                case JoinKind.Cosine: return codex.ExpressionCosineAbout;
                case JoinKind.Tangent: return codex.ExpressionTangentAbout;
                case JoinKind.ArcSine: return codex.ExpressionArcSineAbout;
                case JoinKind.ArcCosine: return codex.ExpressionArcCosineAbout;
                case JoinKind.ArcTangent: return codex.ExpressionArcTangentAbout;
                case JoinKind.ArcTangentOfPoint: return codex.ExpressionArcTangentOfPointAbout;
                case JoinKind.Formatted: return codex.ExpressionFormattedAbout;
                case JoinKind.Is: return codex.ExpressionIsAbout;
                case JoinKind.IsNot: return codex.ExpressionIsNotAbout;
                case JoinKind.Above: return codex.ExpressionAboveAbout;
                case JoinKind.AtLeast: return codex.ExpressionAtLeastAbout;
                case JoinKind.Below: return codex.ExpressionBelowAbout;
                case JoinKind.AtMost: return codex.ExpressionAtMostAbout;
                case JoinKind.Not: return codex.ExpressionNotAbout;
                case JoinKind.And: return codex.ExpressionAndAbout;
                default: return codex.ExpressionOrAbout;
            }
        }

        /// <summary>The words of the tray's piece for the kind of value <paramref name="source" />.</summary>
        public static string Said(Texts texts, ValueSource source)
        {
            switch (source)
            {
                case ValueSource.Reading: return texts.ExpressionReading;
                case ValueSource.Setting: return texts.ExpressionSetting;
                default: return texts.ExpressionState;
            }
        }

        /// <summary>The words of the tray's piece for a value of <paramref name="kind" /> typed in.</summary>
        public static string Said(Texts texts, KindClass kind)
        {
            switch (kind)
            {
                case KindClass.Duration: return texts.ExpressionTypedDuration;
                case KindClass.Text: return texts.ExpressionTypedText;
                case KindClass.Flag: return texts.ExpressionTypedFlag;
                default: return texts.ExpressionTypedNumber;
            }
        }

        /// <summary>The tip of the tray's piece for the kind of value <paramref name="source" />.</summary>
        public static string About(Texts texts, ValueSource source)
        {
            var codex = texts.Codex;
            switch (source)
            {
                case ValueSource.Reading: return codex.ExpressionReadingAbout;
                case ValueSource.Setting: return codex.ExpressionSettingAbout;
                default: return codex.ExpressionStateAbout;
            }
        }
    }
}
