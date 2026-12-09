using System;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json; 
using Supabase;

namespace StrictPeek.Services;

public class SupabaseService
{
    private static SupabaseService? _instance;
    private readonly Client _client;
    private bool _isInitialized = false;
    private readonly string _supabaseUrl;
    private readonly string _supabaseAnonKey;

    public static SupabaseService Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new SupabaseService();
            }
            return _instance;
        }
    }

    private SupabaseService()
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream("StrictPeek.appsettings.json");

        var config = new ConfigurationBuilder();

        if (stream != null)
        {
            config.AddJsonStream(stream);
        }

        var configuration = config.Build();

        _supabaseUrl = configuration["Supabase:Url"] ?? "https://ovutrszqfwbzpsnmdhko.supabase.co";
        _supabaseAnonKey = configuration["Supabase:AnonKey"] ?? "sb_publishable_NIuQ4n1EJ3AtseiEMhW4Rg_Y6MFiQ0I";

        _client = new Client(_supabaseUrl, _supabaseAnonKey, new SupabaseOptions
        {
            AutoRefreshToken = true,
            AutoConnectRealtime = true
        });
    }

    public async Task InitializeAsync()
    {
        if (_isInitialized) return;

        try
        {
            await _client.InitializeAsync();
            _isInitialized = true;
            System.Diagnostics.Debug.WriteLine($"Supabase initialized: {_supabaseUrl}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Supabase initialization failed: {ex.Message}");
        }
    }

    public Client Client => _client;
    public bool IsInitialized => _isInitialized;

  
    public Supabase.Gotrue.Interfaces.IGotrueClient<Supabase.Gotrue.User, Supabase.Gotrue.Session> Auth => _client.Auth;

    public Supabase.Realtime.Interfaces.IRealtimeClient<Supabase.Realtime.RealtimeSocket, Supabase.Realtime.RealtimeChannel> Realtime => _client.Realtime;

    public Supabase.Storage.Interfaces.IStorageClient<Supabase.Storage.Bucket, Supabase.Storage.FileObject> Storage => _client.Storage;
}