
namespace Sprocket.Host.SpaceEngineers.Framework.Language.Reading
{
    /// <summary>
    /// One of the format's own words, as a number rather than as text.
    /// </summary>
    public enum Keyword
    {
        /// <summary>No keyword: a word the format gives no meaning to.</summary>
        None = 0,

        /// <summary>One actual block on the program's construct.</summary>
        Block,
        /// <summary>A logic system, or a system blueprint after <c>blueprint</c>.</summary>
        System,
        /// <summary>One use of a system blueprint on the construct.</summary>
        Instance,
        /// <summary>Which system blueprint an instance uses.</summary>
        Of,
        /// <summary>A sequence of steps.</summary>
        Sequence,
        /// <summary>A trigger started by a moment a block reaches.</summary>
        When,
        /// <summary>A trigger started by a clock, or how often a watched moment is looked for.</summary>
        Every,
        /// <summary>What a trigger does, after what starts it.</summary>
        Then,
        /// <summary>The value a step sets.</summary>
        To,
        /// <summary>A step or trigger that runs a sequence.</summary>
        Run,
        /// <summary>A step that sets a value on some blocks.</summary>
        Set,

        /// <summary>The blocks a member is on, or a flag that holds.</summary>
        On,
        /// <summary>A flag that does not hold, such as a block's switch.</summary>
        Off,
        /// <summary>A test that has to hold on every one of the blocks named.</summary>
        All,
        /// <summary>A test that holds where it holds on any one of the blocks named.</summary>
        Any,
        /// <summary>A step that waits a length of time.</summary>
        Wait,
        /// <summary>A step that waits for a sequence it started to finish.</summary>
        Await,
        /// <summary>A slot every instance has to fill.</summary>
        Required,
        /// <summary>What may fill a slot.</summary>
        Expects,
        /// <summary>What a variable holds, or what answers a slot in an instance.</summary>
        Equals,
        /// <summary>When a logic system was last changed.</summary>
        Changed,
        /// <summary>The name something is called by.</summary>
        As,
        /// <summary>The highest sequence number a logic system has given out, kept where that sequence is gone.</summary>
        Last,

        /// <summary>A step or trigger that abandons a run.</summary>
        Stop,

        /// <summary>A step calling an action on some blocks.</summary>
        Call,

        /// <summary>Which draft of an unfinished format a program was written against.</summary>
        Alpha,

        /// <summary>A slot an instance may leave unanswered.</summary>
        Optional,

        /// <summary>A variable: a name for something on the program's construct.</summary>
        Let,

        /// <summary>A system written against slots, to be used by instances.</summary>
        Blueprint,

        /// <summary>Something a system blueprint needs a construct to provide.</summary>
        Slot,

        /// <summary>A step that runs its block only where a test holds.</summary>
        If,

        /// <summary>What follows an <c>if</c>: another test, or what runs where none held.</summary>
        Else,

        /// <summary>The test that a member equals a value.</summary>
        EqualTo,

        /// <summary>What a slot expects where a signal answers it: a signal, named by the place it is sent from.</summary>
        Signal,

        /// <summary>A test on the total of a number read on every one of the blocks named.</summary>
        Sum,

        /// <summary>The test that a member differs from a value.</summary>
        NotEqualTo,

        /// <summary>The test that a number is below a value.</summary>
        Below,

        /// <summary>The test that a number is above a value.</summary>
        Above,

        /// <summary>The test that a number is at most a value.</summary>
        AtMost,

        /// <summary>The test that a number is at least a value.</summary>
        AtLeast,

        /// <summary>A trigger started each time a signal is sent.</summary>
        Whenever,

        /// <summary>The stored blueprint a logic system was made from, and the version of it.</summary>
        From,

        /// <summary>A test on the average of a number read on every one of the blocks named.</summary>
        Average,

        /// <summary>The <c>|</c> between the options of a type.</summary>
        Bar,

        /// <summary>Declares a type of a logic system: <c>type side = inside | outside</c>.</summary>
        Type,

        /// <summary>What a test of the host says of a namespace: <c>gearbox.lifts is installed</c>.</summary>
        Is,

        /// <summary>A test of the host turned around: <c>gearbox.lifts is not installed</c>.</summary>
        Not,

        /// <summary>Whether the host has a namespace, after <c>is</c>.</summary>
        Installed,

        /// <summary>The smallest value a reading takes across the blocks it names: <c>min gearbox.fill on [ tanks ]</c>.</summary>
        Min,

        /// <summary>The largest value a reading takes across the blocks it names: <c>max gearbox.fill on [ tanks ]</c>.</summary>
        Max,

        /// <summary>A part of a statement not given yet, which only unfinished work holds: <c>wait missing</c>.</summary>
        Missing
    }
}
