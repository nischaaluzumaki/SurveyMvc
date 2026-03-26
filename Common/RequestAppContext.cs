namespace Common
{
    public static class RequestAppContext
    {
        private static readonly AsyncLocal<string> _url
            = new();
        private static readonly AsyncLocal<string> _ip
            = new();
        private static readonly AsyncLocal<string> _userId
            = new();

        public static string RequestUrl
        {
            get => _url.Value ?? "";
            set => _url.Value = value;
        }

        public static string RemoteAddress
        {
            get => _ip.Value ?? "";
            set => _ip.Value = value;
        }

        public static string UserId
        {
            get => _userId.Value ?? "";
            set => _userId.Value = value;
        }
    }
}