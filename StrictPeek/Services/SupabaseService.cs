using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Supabase;

namespace StrictPeek.Services;

public sealed class SupabaseService
{
    private static readonly Lazy<SupabaseService> InstanceHolder = new(() => new SupabaseService());
    private readonly Client _client;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private volatile bool _isInitialized;
    private readonly string _supabaseUrl;
    private readonly string _supabaseAnonKey;

    public static SupabaseService Instance => InstanceHolder.Value;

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
        if (_isInitialized)
        {
            return;
        }

        await _initializationLock.WaitAsync();
        try
        {
            if (_isInitialized)
            {
                return;
            }

            await _client.InitializeAsync();
            _isInitialized = true;
            System.Diagnostics.Debug.WriteLine($"Supabase initialized: {_supabaseUrl}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Supabase initialization failed: {ex}");
            throw;
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    public Client Client => _client;
    public bool IsInitialized => _isInitialized;

  
    public Supabase.Gotrue.Interfaces.IGotrueClient<Supabase.Gotrue.User, Supabase.Gotrue.Session> Auth => _client.Auth;

    public Supabase.Realtime.Interfaces.IRealtimeClient<Supabase.Realtime.RealtimeSocket, Supabase.Realtime.RealtimeChannel> Realtime => _client.Realtime;

    public Supabase.Storage.Interfaces.IStorageClient<Supabase.Storage.Bucket, Supabase.Storage.FileObject> Storage => _client.Storage;
}