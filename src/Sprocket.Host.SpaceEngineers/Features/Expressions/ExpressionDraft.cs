using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using System;
using System.Collections.Generic;

namespace Sprocket.Host.SpaceEngineers.Features.Expressions
{
    /// <summary>
    /// An expression as it is being built, with empty places still to fill: what is filled, wrapped in a box, moved and
    /// removed, and each change taken back and done again.
    /// </summary>
    public sealed class ExpressionDraft
    {
        /// <summary>How many places a piece can be set aside in.</summary>
        public const int AsideCount = 3;

        readonly List<DraftPiece[]> _earlier = new List<DraftPiece[]>();
        readonly List<DraftPiece[]> _later = new List<DraftPiece[]>();

        // The expression first, then each place set aside, an empty place where nothing is set aside there: each a whole of its
        // own, which every change works on alike.
        readonly DraftPiece[] _tops = new DraftPiece[1 + AsideCount];
        DraftValue _retyping;

        /// <summary>A draft of <paramref name="start" />, or one empty place where it is null, with nothing set aside.</summary>
        public ExpressionDraft(Expression start)
        {
            _tops[0] = start == null ? new DraftHole() : From(start);
            for (var i = 1; i < _tops.Length; i++)
                _tops[i] = new DraftHole();
        }

        /// <summary>Raised after every change, undone and redone ones included.</summary>
        public event Action Changed;

        /// <summary>Raised as a fixed value is typed over, the rest of the expression left as it is.</summary>
        public event Action Retyped;

        /// <summary>The whole expression.</summary>
        public DraftPiece Root => _tops[0];

        /// <summary>What is set aside in the place at <paramref name="slot" />, outside the expression: a piece, or an empty place.</summary>
        public DraftPiece Aside(int slot) => _tops[1 + slot];

        /// <summary>Whether <paramref name="piece" /> stands in a place set aside rather than in the expression.</summary>
        public bool IsAside(DraftPiece piece) => TopOf(piece) > 0;

        /// <summary>Whether there is a change to take back.</summary>
        public bool CanUndo => _earlier.Count > 0;

        /// <summary>Whether there is a change taken back to do again.</summary>
        public bool CanRedo => _later.Count > 0;

        /// <summary>Whether no place is left empty.</summary>
        public bool IsWhole => Built() != null;

        /// <summary>Puts <paramref name="piece" />, a new value or box, in the empty place <paramref name="hole" />.</summary>
        public void Fill(DraftHole hole, DraftPiece piece)
        {
            Change(tops => Replaced(tops, hole, piece));
        }

        /// <summary>
        /// Puts <paramref name="piece" /> in a new box of <paramref name="kind" />, in its first place, where it stood, as
        /// <paramref name="placed" /> makes it there where given.
        /// </summary>
        public void Wrap(DraftPiece piece, JoinKind kind, Func<DraftPiece, DraftPiece> placed = null)
        {
            Change(tops => Wrapped(tops, piece, kind, placed));
        }

        /// <summary>
        /// Moves <paramref name="piece" /> to the empty place <paramref name="hole" />, leaving its own place empty, as
        /// <paramref name="placed" /> makes it there where given; either may be in the expression or set aside.
        /// </summary>
        public void Move(DraftPiece piece, DraftHole hole, Func<DraftPiece, DraftPiece> placed = null)
        {
            Change(tops => Moved(tops, piece, hole, placed));
        }

        /// <summary>Puts <paramref name="with" />, a new value or box, where <paramref name="piece" /> stands, an empty place or a value.</summary>
        public void Replace(DraftPiece piece, DraftPiece with)
        {
            Change(tops => Replaced(tops, piece, with));
        }

        /// <summary>Takes <paramref name="piece" /> out, with everything in it, leaving its place empty.</summary>
        public void Remove(DraftPiece piece)
        {
            Change(tops => Replaced(tops, piece, new DraftHole()));
        }

        /// <summary>
        /// Makes <paramref name="value" /> <paramref name="atom" /> as it is typed over; the typing of one value, until anything
        /// else changes, is one change to take back.
        /// </summary>
        public void Retype(DraftValue value, Expression atom)
        {
            if (_retyping != value)
            {
                _earlier.Add(Copied());
                _later.Clear();
                _retyping = value;
            }

            value.Atom = atom;
            Retyped?.Invoke();
        }

        /// <summary>
        /// Works out every part with no empty place in it as far as it can be while it comes to the same, what values are read
        /// as told by <paramref name="types" />, as one change; returns whether anything changed.
        /// </summary>
        public bool Optimize(ITypeScope types)
        {
            var optimized = Optimized(Root, types);
            if (Written(optimized) == Written(Root))
                return false;

            Change(tops => tops[0] = optimized);
            return true;
        }

        /// <summary>
        /// What Optimize makes of <paramref name="piece" /> itself once its parts are worked out, what values are read as told by
        /// <paramref name="types" />, or null where it stays as it is; <paramref name="stays" /> is the place of the part that
        /// takes its place alone, or -1 where none does.
        /// </summary>
        public static DraftPiece Folds(DraftPiece piece, ITypeScope types, out int stays)
        {
            stays = -1;
            var join = piece as DraftJoin;
            if (join == null || Built(piece) == null)
                return null;

            var parts = new List<DraftPiece>();
            foreach (var part in join.Parts)
                parts.Add(From(Folding.Fold(Built(part), types)));

            var whole = new DraftJoin(join.Kind, parts);
            var folded = From(Folding.Fold(Built(whole), types));
            var written = Written(folded);
            if (written == Written(whole))
                return null;

            for (var i = 0; i < parts.Count && stays < 0; i++)
            {
                if (Written(parts[i]) == written)
                    stays = i;
            }

            return folded;
        }

        /// <summary>Takes the last change back.</summary>
        public void Undo()
        {
            if (!CanUndo)
                return;

            _retyping = null;
            _later.Add(Current());
            Restore(_earlier[_earlier.Count - 1]);
            _earlier.RemoveAt(_earlier.Count - 1);
            Changed?.Invoke();
        }

        /// <summary>Does the last change taken back again.</summary>
        public void Redo()
        {
            if (!CanRedo)
                return;

            _retyping = null;
            _earlier.Add(Current());
            Restore(_later[_later.Count - 1]);
            _later.RemoveAt(_later.Count - 1);
            Changed?.Invoke();
        }

        /// <summary>What the whole expression would be after <paramref name="piece" /> filled <paramref name="hole" />, the draft left as it is.</summary>
        public DraftPiece TriedFill(DraftHole hole, DraftPiece piece)
        {
            var tops = Copied();
            Replaced(tops, Matching(tops, hole), piece.Copied());
            return tops[0];
        }

        /// <summary>What the whole expression would be after <paramref name="with" /> was put where <paramref name="piece" /> stands, the draft left as it is.</summary>
        public DraftPiece TriedReplace(DraftPiece piece, DraftPiece with)
        {
            var tops = Copied();
            Replaced(tops, Matching(tops, piece), with.Copied());
            return tops[0];
        }

        /// <summary>What the whole expression would be after <paramref name="piece" /> was put in a box of <paramref name="kind" />, the draft left as it is.</summary>
        public DraftPiece TriedWrap(DraftPiece piece, JoinKind kind)
        {
            var tops = Copied();
            Wrapped(tops, Matching(tops, piece), kind);
            return tops[0];
        }

        /// <summary>
        /// What the whole expression would be after <paramref name="piece" /> moved to <paramref name="hole" />, the draft left
        /// as it is; null where the place is inside the piece itself.
        /// </summary>
        public DraftPiece TriedMove(DraftPiece piece, DraftHole hole)
        {
            if (Holds(piece, hole))
                return null;

            var tops = Copied();
            Moved(tops, Matching(tops, piece), (DraftHole)Matching(tops, hole));
            return tops[0];
        }

        /// <summary>The expression the draft is, or null while any place is empty.</summary>
        public Expression Built() => Built(Root);

        /// <summary>The expression the draft is as it stands, each empty place in it <c>missing</c>.</summary>
        public Expression Unfinished() => Built(Root, true);

        /// <summary>The expression <paramref name="piece" /> is, or null where any place in it is empty.</summary>
        public static Expression Built(DraftPiece piece) => Built(piece, false);

        /// <summary>The expression <paramref name="piece" /> is; where a place in it is empty, <c>missing</c> in it where <paramref name="unfinished" />, else null.</summary>
        static Expression Built(DraftPiece piece, bool unfinished)
        {
            var value = piece as DraftValue;
            if (value != null)
                return value.Atom.Copied();

            var join = piece as DraftJoin;
            if (join == null)
                return unfinished ? new MissingOperand() : null;

            var parts = new List<Expression>();
            foreach (var part in join.Parts)
            {
                var built = Built(part, unfinished);
                if (built == null)
                    return null;

                parts.Add(built);
            }

            if (JoinKinds.Compares(join.Kind))
                return new Comparing(JoinKinds.RelationOf(join.Kind), parts[0], parts[1]);

            switch (join.Kind)
            {
                case JoinKind.Not: return new Inversion(parts[0]);
                case JoinKind.And: return new Logical(Connective.And, parts[0], parts[1]);
                case JoinKind.Or: return new Logical(Connective.Or, parts[0], parts[1]);
                case JoinKind.Add: return new Arithmetic(Operator.Add, parts[0], parts[1]);
                case JoinKind.Subtract: return new Arithmetic(Operator.Subtract, parts[0], parts[1]);
                case JoinKind.Multiply: return new Arithmetic(Operator.Multiply, parts[0], parts[1]);
                case JoinKind.Divide: return new Arithmetic(Operator.Divide, parts[0], parts[1]);
                case JoinKind.Negate: return new Negation(parts[0]);
                case JoinKind.Lowest: return new Function(FunctionKind.Min, parts);
                case JoinKind.Highest: return new Function(FunctionKind.Max, parts);
                case JoinKind.Rounded: return new Function(FunctionKind.Round, parts);
                default: return new Function(FunctionKind.Abs, parts);
            }
        }

        /// <summary>The draft piece <paramref name="expression" /> is shown as: its boxes, and its values within them.</summary>
        public static DraftPiece From(Expression expression)
        {
            var arithmetic = expression as Arithmetic;
            if (arithmetic != null)
                return new DraftJoin(JoinKinds.Of(arithmetic.Op), new[] { From(arithmetic.Left), From(arithmetic.Right) });

            var negation = expression as Negation;
            if (negation != null)
                return new DraftJoin(JoinKind.Negate, new[] { From(negation.Operand) });

            var comparing = expression as Comparing;
            if (comparing != null)
                return new DraftJoin(JoinKinds.Of(comparing.Relation), new[] { From(comparing.Left), From(comparing.Right) });

            var logical = expression as Logical;
            if (logical != null)
                return new DraftJoin(JoinKinds.Of(logical.Joins), new[] { From(logical.Left), From(logical.Right) });

            var inversion = expression as Inversion;
            if (inversion != null)
                return new DraftJoin(JoinKind.Not, new[] { From(inversion.Operand) });

            // A part not given yet is an empty place, to be filled.
            if (expression is MissingOperand)
                return new DraftHole();

            var function = expression as Function;
            if (function == null)
                return new DraftValue(expression.Copied());

            var parts = new List<DraftPiece>();
            foreach (var argument in function.Arguments)
                parts.Add(From(argument));

            return new DraftJoin(JoinKinds.Of(function.Kind), parts);
        }

        /// <summary>Whether <paramref name="inner" /> is <paramref name="outer" /> or stands somewhere inside it.</summary>
        public static bool Holds(DraftPiece outer, DraftPiece inner)
        {
            for (var at = inner; at != null; at = at.Parent)
            {
                if (at == outer)
                    return true;
            }

            return false;
        }

        void Change(Action<DraftPiece[]> change)
        {
            _retyping = null;
            _earlier.Add(Copied());
            _later.Clear();
            change(_tops);
            Changed?.Invoke();
        }

        // The draft as it stands, to be taken back to.
        DraftPiece[] Current() => (DraftPiece[])_tops.Clone();

        // A copy of the draft as it stands, which later changes leave as it is.
        DraftPiece[] Copied()
        {
            var copy = new DraftPiece[_tops.Length];
            for (var i = 0; i < _tops.Length; i++)
                copy[i] = _tops[i].Copied();

            return copy;
        }

        void Restore(DraftPiece[] tops)
        {
            Array.Copy(tops, _tops, _tops.Length);
        }

        // Where in _tops the whole piece stands in is, or -1 where it stands in none of them.
        int TopOf(DraftPiece piece)
        {
            var top = piece;
            while (top.Parent != null)
                top = top.Parent;

            return Array.IndexOf(_tops, top);
        }

        // The piece in tops, a copy of the draft, that stands where piece stands in the draft.
        DraftPiece Matching(DraftPiece[] tops, DraftPiece piece) => At(tops[TopOf(piece)], PathOf(piece));

        // A copy of piece, each part of it with no empty place worked out.
        static DraftPiece Optimized(DraftPiece piece, ITypeScope types)
        {
            var built = Built(piece);
            if (built != null)
                return From(Folding.Fold(built, types));

            var join = piece as DraftJoin;
            if (join == null)
                return piece.Copied();

            var parts = new List<DraftPiece>();
            foreach (var part in join.Parts)
                parts.Add(Optimized(part, types));

            return new DraftJoin(join.Kind, parts);
        }

        // How piece reads, a question mark for each empty place, to tell whether two drafts are the same.
        static string Written(DraftPiece piece)
        {
            var value = piece as DraftValue;
            if (value != null)
                return value.Atom.Written;

            var join = piece as DraftJoin;
            if (join == null)
                return "?";

            var parts = new List<string>();
            foreach (var part in join.Parts)
                parts.Add(Written(part));

            return join.Kind + "(" + string.Join(", ", parts) + ")";
        }

        static void Wrapped(DraftPiece[] tops, DraftPiece piece, JoinKind kind, Func<DraftPiece, DraftPiece> placed = null)
        {
            var join = new DraftJoin(kind);
            Replaced(tops, piece, join);
            join.Set(0, placed == null ? piece : placed(piece));
        }

        static void Moved(DraftPiece[] tops, DraftPiece piece, DraftHole hole, Func<DraftPiece, DraftPiece> placed = null)
        {
            Replaced(tops, piece, new DraftHole());
            Replaced(tops, hole, placed == null ? piece : placed(piece));
        }

        // Puts with where old stood in tops: in the box holding it, or as the whole of the expression or a place set aside.
        static void Replaced(DraftPiece[] tops, DraftPiece old, DraftPiece with)
        {
            var parent = old.Parent;
            if (parent != null)
            {
                parent.Set(parent.IndexOf(old), with);
                return;
            }

            with.Parent = null;
            tops[Array.IndexOf(tops, old)] = with;
        }

        // The places to go through from the whole the piece stands in down to the piece.
        static List<int> PathOf(DraftPiece piece)
        {
            var path = new List<int>();
            for (var at = piece; at.Parent != null; at = at.Parent)
                path.Insert(0, at.Parent.IndexOf(at));

            return path;
        }

        static DraftPiece At(DraftPiece root, List<int> path)
        {
            var at = root;
            foreach (var index in path)
                at = ((DraftJoin)at).Parts[index];

            return at;
        }
    }
}
