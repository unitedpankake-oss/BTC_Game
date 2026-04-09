namespace JanIvanProject.Services
{
    public class WalletService
    {
        private static readonly Random _random = new();

        public bool IsConnected { get; private set; }
        public string WalletAddress { get; private set; } = string.Empty;

        public event Action? OnWalletChanged;

        public void ConnectWallet()
        {
            var bytes = new byte[20];
            _random.NextBytes(bytes);
            WalletAddress = "bc1q" + BitConverter.ToString(bytes).Replace("-", "").ToLower().Substring(0, 32);
            IsConnected = true;
            OnWalletChanged?.Invoke();
        }

        public void DisconnectWallet()
        {
            IsConnected = false;
            WalletAddress = string.Empty;
            OnWalletChanged?.Invoke();
        }

        public string GetShortenedAddress()
        {
            if (string.IsNullOrEmpty(WalletAddress) || WalletAddress.Length < 12)
                return WalletAddress;
            return $"{WalletAddress.Substring(0, 8)}...{WalletAddress.Substring(WalletAddress.Length - 4)}";
        }
    }
}
