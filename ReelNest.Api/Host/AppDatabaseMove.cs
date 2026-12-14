namespace ReelNest.Api.Host
{
    /// <summary>
    /// What happens on start to the database of an install from before the rename (R87), decided from which files exist.
    /// The old database is first brought to one file (its WAL and journal folded in), so the move itself is one rename:
    /// no start can find it half moved. Files of the new name without a new database belong to nothing and go first.
    /// </summary>
    public sealed record AppDatabaseMove(bool Move, bool KeepBoth, IReadOnlyList<string> Delete)
    {
        /// <summary>The files SQLite keeps beside a database file.</summary>
        public static readonly string[] Sidecars = ["-wal", "-shm", "-journal"];

        public static readonly AppDatabaseMove Nothing = new(false, false, []);

        public static AppDatabaseMove Plan(string oldFile, string newFile, Func<string, bool> exists)
        {
            if (!exists(oldFile))
                return Nothing;
            if (exists(newFile))
                return new(false, true, []);
            return new(true, false, Sidecars.Select(suffix => newFile + suffix).Where(exists).ToList());
        }

        public bool Equals(AppDatabaseMove? other) =>
            other is not null && Move == other.Move && KeepBoth == other.KeepBoth && Delete.SequenceEqual(other.Delete);

        public override int GetHashCode() => HashCode.Combine(Move, KeepBoth, Delete.Count);
    }
}
