using ZeldaGame.Engine;
using ZeldaGame.Game.Save;

namespace ZeldaGame.Game.Title;

/// <summary>
/// NES 3-slot file select screen. Shows player name, heart count, death count per slot.
/// Stub implementation for compilation; full implementation in Plan 03.
/// </summary>
public class FileSelectScreen
{
    private readonly SaveManager _saveManager;
    private SaveData?[] _slots = new SaveData?[3];

    public int CursorIndex { get; private set; }
    public bool IsEliminateMode { get; private set; }
    public SaveData? SelectedSaveData { get; private set; }

    public FileSelectScreen(SaveManager saveManager)
    {
        _saveManager = saveManager;
    }

    /// <summary>
    /// Called when entering the file select screen.
    /// </summary>
    public void Enter()
    {
        _slots = _saveManager.GetAllSlots();
        CursorIndex = 0;
        IsEliminateMode = false;
        SelectedSaveData = null;
    }

    /// <summary>
    /// Update file select screen. Returns target GameMode or null to stay.
    /// </summary>
    public GameMode? Update(InputState input)
    {
        if (input.IsButtonDown(NesButton.Select))
        {
            IsEliminateMode = !IsEliminateMode;
            return null;
        }

        if (input.IsButtonDown(NesButton.Up))
        {
            CursorIndex = (CursorIndex - 1 + 3) % 3;
            return null;
        }

        if (input.IsButtonDown(NesButton.Down))
        {
            CursorIndex = (CursorIndex + 1) % 3;
            return null;
        }

        if (input.IsButtonDown(NesButton.A))
        {
            if (IsEliminateMode)
            {
                _saveManager.DeleteSlot(CursorIndex + 1);
                _slots[CursorIndex] = null;
                return null;
            }

            var save = _slots[CursorIndex];
            if (save != null)
            {
                SelectedSaveData = save;
                return GameMode.Playing;
            }
            else
            {
                return GameMode.NameEntry;
            }
        }

        return null;
    }

    /// <summary>
    /// Render the file select screen.
    /// </summary>
    public void Render(PixelBuffer buffer)
    {
        // Stub: full rendering in Plan 03
        buffer.Clear(0x00, 0x00, 0x00, 0xFF);
    }
}
