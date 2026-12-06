namespace Endalor.Core.Common
{
    public readonly struct CommandResult
    {
        private CommandResult(bool isSuccess, string error)
        {
            IsSuccess = isSuccess;
            Error = error;
        }

        public bool IsSuccess { get; }

        /// <summary>Причина отказа; пустая строка при успехе.</summary>
        public string Error { get; }

        public static CommandResult Ok() => new CommandResult(true, string.Empty);

        public static CommandResult Fail(string error) => new CommandResult(false, error);

        public override string ToString() => IsSuccess ? "Ok" : $"Fail: {Error}";
    }
}
