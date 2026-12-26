#nullable enable
using System.Runtime.CompilerServices;

namespace Vaporsoft;

/// <summary>
/// How things arrive and leave: quick at first, then slower, and leaving is shorter than arriving.
/// While <see cref="Motion.IsReduced"/> is on everything is there, or gone, at once.
/// </summary>
static class Moves
{
    /// <summary>The times of the design system, in milliseconds.</summary>
    public const double Quick = 140, Base = 220, Slow = 360;

    // The last thing an element was told to do. It ends one that is still under way.
    static readonly ConditionalWeakTable<Element, Action> Running = [];

    /// <summary>Brings an element in, from a place and a size to its own.</summary>
    public static void Enter(Element element, double x = 0, double y = 0, double scale = 1, double time = Base) => Play(element, true, x, y, scale, time, null);

    /// <summary>Takes an element away, and then calls.</summary>
    public static void Leave(Element element, Action gone, double x = 0, double y = 0, double scale = 1, double time = Quick) => Play(element, false, x, y, scale, time, gone);

    /// <summary>Ends what an element is doing: it stands where it belongs, or it is gone.</summary>
    public static void Finish(Element element) { if (Running.TryGetValue(element, out var end)) end(); }

    static void Play(Element element, bool enters, double x, double y, double scale, double time, Action? then)
    {
        Finish(element);
        if (Motion.IsReduced) { then?.Invoke(); return; }
        var done = false;
        void Pose(double way) => Ui.Pose(element, 1 - way, x * way, y * way, 1 - (1 - scale) * way);
        void End()
        {
            if (done) return;
            done = true;
            Running.Remove(element);
            // Something that left comes back as it was.
            Pose(0);
            then?.Invoke();
        }
        Running.Add(element, End);
        Pose(enters ? 1 : 0);
        Ui.Frames(element, at =>
        {
            if (done) return false;
            if (at >= time) { End(); return false; }
            var left = Math.Pow(1 - at / time, 4);
            Pose(enters ? left : 1 - left);
            return true;
        });
    }
}
