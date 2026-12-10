using Simulant.Simulation.Options;

namespace Simulant.Content.U7a.Presets
{
    internal enum Dir4
    {
        [RandomEnum(N, W, S, E)]
        Random = -1,
        N = 0, W = 1, S = 2, E = 3
    }

    internal enum ExerciseDirection
    {
        [RandomEnum(N, NW, W, SW, S, SE, E, NE)]
        Random = -1,
        N = 0, NW = 1, W = 2, SW = 3, S = 4, SE = 5, E = 6, NE = 7
    }

    internal enum ExerciseTurn
    {
        [RandomEnum(Clockwise, Counterclockwise)]
        Random,
        Clockwise,
        Counterclockwise
    }

    internal static class U7aExerciseOptions
    {
        internal static ComboBoxOption<Dir4> Direction4(string property, string label)
            => new ComboBoxOption<Dir4>(property, label, Dir4.Random, new Map<Dir4>
            {
                [Dir4.Random] = "隨機",
                [Dir4.N] = "北 (0)",
                [Dir4.W] = "西 (1)",
                [Dir4.S] = "南 (2)",
                [Dir4.E] = "東 (3)"
            });

        internal static ComboBoxOption<ExerciseDirection> Direction(string property, string label)
            => new ComboBoxOption<ExerciseDirection>(property, label, ExerciseDirection.Random, new Map<ExerciseDirection>
            {
                [ExerciseDirection.Random] = "隨機", [ExerciseDirection.N] = "北 (0)", [ExerciseDirection.NW] = "西北 (1)",
                [ExerciseDirection.W] = "西 (2)", [ExerciseDirection.SW] = "西南 (3)", [ExerciseDirection.S] = "南 (4)",
                [ExerciseDirection.SE] = "東南 (5)", [ExerciseDirection.E] = "東 (6)", [ExerciseDirection.NE] = "東北 (7)"
            });

        internal static ComboBoxOption<ExerciseTurn> Turn(string property, string label)
            => new ComboBoxOption<ExerciseTurn>(property, label, ExerciseTurn.Random, new Map<ExerciseTurn>
            {
                [ExerciseTurn.Random] = "隨機", [ExerciseTurn.Clockwise] = "順時針", [ExerciseTurn.Counterclockwise] = "逆時針"
            });

        internal static CheckBoxOption FastOpeningOption() => new CheckBoxOption("FastOpening", "開場讀條加速", false,
            "開場詠唱縮短為 1 秒，後續機制同步提前。");
    }
}
