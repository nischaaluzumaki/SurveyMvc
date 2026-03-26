namespace Common
{
    public static class StackTraceFormatter
    {
        public static string Format(string? stackTrace)
        {
            if (string.IsNullOrWhiteSpace(stackTrace))
                return "│   (no stack trace)";

            return string.Join(
                Environment.NewLine,
                stackTrace
                    .Split(new[] { "\r\n", "\r", "\n" },
                        StringSplitOptions.None)
                    .Where(l => !string.IsNullOrWhiteSpace(l))
                    .Select(l => $"│   {l.Trim()}"));
        }
    }
}