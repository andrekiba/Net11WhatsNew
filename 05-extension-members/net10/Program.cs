IEnumerable<string> morning = IEnumerable<string>.FromAgenda("Runtime Async; Union types");
IEnumerable<string> afternoon = IEnumerable<string>.FromAgenda("Closed hierarchies; Extension members");
IEnumerable<string> sessions = morning + afternoon;

Console.WriteLine($"Agenda: {string.Join(", ", sessions)}");
Console.WriteLine($"Empty agenda: {sessions.IsEmpty}");
Console.WriteLine($"Second session: {sessions.SessionAt(1)}");

public static class SessionSequenceExtensions
{
    extension(IEnumerable<string> sessions)
    {
        public bool IsEmpty => !sessions.Any();

        public string SessionAt(int index) => sessions.ElementAt(index);
    }

    extension(IEnumerable<string>)
    {
        public static IEnumerable<string> FromAgenda(string agenda)
            => agenda.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        public static IEnumerable<string> operator +(IEnumerable<string> first, IEnumerable<string> second)
            => first.Concat(second);
    }
}
