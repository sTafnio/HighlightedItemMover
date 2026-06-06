using System;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using ExileCore2;
using Vector2 = System.Numerics.Vector2;

namespace HighlightedItemMover;

public class HighlightedItemMover : BaseSettingsPlugin<HighlightedItemMoverSettings>, IDisposable
{
    private bool _movedMouse = false;
    private HttpListener _httpListener;
    private bool _isRunning = false;
    private int _currentPort = 0;

    public override bool Initialise()
    {
        SyncServer();
        return true;
    }

    private void SyncServer()
    {
        bool shouldRun = Settings.EnableServer.Value;
        int targetPort = Settings.ServerPort.Value;

        if (shouldRun)
        {
            if (!_isRunning || _currentPort != targetPort)
            {
                StopLocalServer();
                StartLocalServer(targetPort);
            }
        }
        else
        {
            if (_isRunning)
            {
                StopLocalServer();
            }
        }
    }

    private void StartLocalServer(int port)
    {
        try
        {
            _httpListener = new HttpListener();
            _httpListener.Prefixes.Add($"http://localhost:{port}/");
            _httpListener.Start();
            _isRunning = true;
            _currentPort = port;

            // Start listening in a background thread so it doesn't block the main game thread
            Task.Run(async () =>
            {
                while (_isRunning && _httpListener.IsListening)
                {
                    try
                    {
                        var context = await _httpListener.GetContextAsync();
                        ProcessRequest(context);
                    }
                    catch (HttpListenerException)
                    {
                        // Expected exception when listener is stopped
                    }
                    catch (Exception ex)
                    {
                        LogError($"Error in HTTP server: {ex.Message}", 3);
                    }
                }
            });
        }
        catch (Exception ex)
        {
            LogError($"Failed to start HTTP server: {ex.Message}", 5);
        }
    }

    private void StopLocalServer()
    {
        _isRunning = false;
        _currentPort = 0;
        if (_httpListener != null)
        {
            try
            {
                _httpListener.Stop();
                _httpListener.Close();
            }
            catch (Exception ex)
            {
                LogError($"Error closing HTTP server: {ex.Message}", 3);
            }
            finally
            {
                _httpListener = null;
            }
        }
    }

    private void ProcessRequest(HttpListenerContext context)
    {
        var response = context.Response;

        // Convert the ReadyToTeleport boolean state to a lowercase JSON boolean string: "true" or "false"
        string responseString = ReadyToTeleport() ? "true" : "false";
        byte[] buffer = Encoding.UTF8.GetBytes(responseString);

        response.ContentLength64 = buffer.Length;
        response.ContentType = "application/json";

        // Enable CORS so external web browsers can query this endpoint
        response.Headers.Add("Access-Control-Allow-Origin", "*");

        using (var output = response.OutputStream)
        {
            output.Write(buffer, 0, buffer.Length);
        }
    }

    private bool ReadyToTeleport()
    {
        if (!GameController.Game.IsInGameState || GameController.Game.IsLoadingState || GameController.Game.IsEscapeState) return false;
        if (!GameController.Area.CurrentArea.IsHideout && !GameController.Area.CurrentArea.IsTown) return false;
        if (GameController.IngameState.IngameUi.PurchaseWindowHideout.IsVisible) return false;

        return true;
    }

    public override void AreaChange(AreaInstance area)
    {
        _movedMouse = false;
    }

    public override void Tick()
    {
        // Sync server status dynamically with any settings changes
        SyncServer();

        if (!Settings.EnableMouseMove.Value) return;

        if (_movedMouse) return;

        var merchantTabContainer = GameController.IngameState?.IngameUi?.PurchaseWindowHideout?.TabContainer;
        if (merchantTabContainer is null) return;

        var highlightedItem = merchantTabContainer.Inventories?.FirstOrDefault()?.Inventory?.Highlights?.FirstOrDefault();
        if (highlightedItem is null) return;

        var gameWindow = GameController.Window.GetWindowRectangleReal();
        var highlightedItemPos = highlightedItem.Position.ToVector2();
        var merchantWindowPos = merchantTabContainer.GetClientRect();
        var slotPixelSize = merchantWindowPos.Size / 12;

        var cursorTargetPos = new Vector2(
            gameWindow.Left + merchantWindowPos.Left + ((highlightedItemPos.X + 0.5f) * slotPixelSize.X),
            gameWindow.Top + merchantWindowPos.Top + ((highlightedItemPos.Y + 0.5f) * slotPixelSize.Y));

        Input.SetCursorPos(cursorTargetPos);
        _movedMouse = true;
    }

    public override void OnClose()
    {
        StopLocalServer();
    }
}