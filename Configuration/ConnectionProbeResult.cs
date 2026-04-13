namespace Nastiks.Configuration
{
    public sealed class ConnectionProbeResult
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; }
        public string TechnicalMessage { get; set; }

        public static ConnectionProbeResult Success(string message)
        {
            return new ConnectionProbeResult
            {
                IsSuccess = true,
                Message = message
            };
        }

        public static ConnectionProbeResult Fail(string message, string technicalMessage = null)
        {
            return new ConnectionProbeResult
            {
                IsSuccess = false,
                Message = message,
                TechnicalMessage = technicalMessage
            };
        }
    }
}
