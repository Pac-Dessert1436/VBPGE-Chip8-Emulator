Imports System.Windows.Forms
Imports VbPixelGameEngine

''' <summary>
''' Main application class for the VBPGE CHIP-8 Emulator.
''' Handles user input, rendering, and emulator lifecycle management.
''' </summary>
Friend NotInheritable Class Program
    Inherits PixelGameEngine

    ''' <summary>
    ''' The CHIP-8 virtual machine instance.
    ''' </summary>
    Private m_machine As Chip8Machine

    ''' <summary>
    ''' The sound processor for generating audio output.
    ''' </summary>
    Private m_soundProcessor As SoundProcessor

    ''' <summary>
    ''' Path to the currently loaded CHIP-8 ROM file.
    ''' </summary>
    Private m_chip8FileName As String

    ''' <summary>
    ''' Array of available keyboard keys mapped to CHIP-8 controls.
    ''' </summary>
    Private m_availableKeys As Key()

    ''' <summary>
    ''' Sprite used for foreground (pixels that are ON).
    ''' </summary>
    Private m_foreImage As Sprite

    ''' <summary>
    ''' Sprite used for background (pixels that are OFF).
    ''' </summary>
    Private m_backImage As Sprite

    ''' <summary>
    ''' Flag indicating whether the keyboard mapping screen is displayed.
    ''' </summary>
    Private m_showKeyboardMapping As Boolean

    ''' <summary>
    ''' Timer for tracking emulator cycle execution.
    ''' </summary>
    Private _cycleTimer As Single

    ''' <summary>
    ''' Timer for tracking frame rendering rate.
    ''' </summary>
    Private _frameTimer As Single

    ''' <summary>
    ''' Scale factor for CHIP-8 display pixels (24x24 pixels per CHIP-8 pixel).
    ''' </summary>
    Private Const SPRITE_SCALE As Integer = 24

    ''' <summary>
    ''' Width of the emulator viewport in pixels.
    ''' </summary>
    Private Const VIEWPORT_WIDTH As Integer = Chip8Machine.WIDTH * SPRITE_SCALE

    ''' <summary>
    ''' Height of the emulator viewport in pixels.
    ''' </summary>
    Private Const VIEWPORT_HEIGHT As Integer = (Chip8Machine.HEIGHT + 1) * SPRITE_SCALE

    ''' <summary>
    ''' Initializes a new instance of the <see cref="Program"/> class.
    ''' Sets the application name for the window title.
    ''' </summary>
    Friend Sub New()
        AppName = "VBPGE CHIP-8 Emulator"
    End Sub

    ''' <summary>
    ''' Called during application initialization. Handles cartridge selection and resource loading.
    ''' </summary>
    ''' <returns>True if initialization succeeds, False otherwise.</returns>
    Protected Overrides Function OnUserCreate() As Boolean
        SetPixelMode(Pixel.Mode.Mask)  ' Handle possible transparent color in sprites
        Font = PgeFont.Cga()   ' Use a new 8x8 font with the IBM CGA characters

        Dim cartName = InputBox(
            "Enter name of CHIP-8 cartridge (without the .ch8 extension):", 
            "VBPGE CHIP-8 Emulator")
        If String.IsNullOrWhiteSpace(cartName) Then
            MessageBox.Show("Cartridge name cannot be empty.", "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return False
        End If
        Dim fileName = $"cartridges\{cartName}.ch8"
        If Not IO.File.Exists(fileName) Then
            MessageBox.Show($"Cartridge '{cartName}.ch8' not found in cartridges folder.", "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return False
        End If
        m_chip8FileName = fileName
        m_machine = New Chip8Machine(fileName)
        m_soundProcessor = New SoundProcessor()
        _cycleTimer = 0.0F
        _frameTimer = 0.0F
        m_availableKeys = {
            Key.K1, Key.K2, Key.K3, Key.K4,
            Key.Q, Key.W, Key.E, Key.R,
            Key.A, Key.S, Key.D, Key.F,
            Key.Z, Key.X, Key.C, Key.V
        }
        m_foreImage = New Sprite("images/foreground.png")
        m_backImage = New Sprite("images/background.png")
        m_showKeyboardMapping = False
        Return True
    End Function

    ''' <summary>
    ''' Called every frame to update the emulator state and handle user input.
    ''' </summary>
    ''' <param name="elapsedTime">Time elapsed since the last frame in seconds.</param>
    ''' <returns>True to continue running, False to exit.</returns>
    Protected Overrides Function OnUserUpdate(elapsedTime As Single) As Boolean
        If m_showKeyboardMapping Then
            Return HandleKeyboardMappingScreen()
        Else
            HandleEmulatorScreen(elapsedTime)
        End If

        Return Not GetKey(Key.ESCAPE).Pressed
    End Function

    ''' <summary>
    ''' Renders the keyboard mapping screen showing CHIP-8 to keyboard key mappings.
    ''' </summary>
    ''' <returns>True to continue running, False to exit.</returns>
    Private Function HandleKeyboardMappingScreen() As Boolean
        FillRect(0, 0, VIEWPORT_WIDTH, VIEWPORT_HEIGHT, Presets.Black)

        Dim leftColumnX = VIEWPORT_WIDTH \ 5
        Dim rightColumnX = leftColumnX + 500
        Dim yOffset = VIEWPORT_HEIGHT \ 4

        DrawString(VIEWPORT_WIDTH \ 3 - 100, yOffset, "Keyboard Mapping", Presets.White, 4)
        yOffset += 80
        DrawString(leftColumnX, yOffset, "CHIP-8 Keys", Presets.Cyan, 3)
        DrawString(rightColumnX, yOffset, "Keyboard", Presets.Cyan, 3)
        yOffset += 40
        DrawString(leftColumnX, yOffset, "1 2 3 C", Presets.White, 3)
        DrawString(rightColumnX, yOffset, "1 2 3 4", Presets.White, 3)
        yOffset += 30
        DrawString(leftColumnX, yOffset, "4 5 6 D", Presets.White, 3)
        DrawString(rightColumnX, yOffset, "Q W E R", Presets.White, 3)
        yOffset += 30
        DrawString(leftColumnX, yOffset, "7 8 9 E", Presets.White, 3)
        DrawString(rightColumnX, yOffset, "A S D F", Presets.White, 3)
        yOffset += 30
        DrawString(leftColumnX, yOffset, "A 0 B F", Presets.White, 3)
        DrawString(rightColumnX, yOffset, "Z X C V", Presets.White, 3)
        yOffset += 100
        DrawString(leftColumnX, yOffset, "Press '5' to return to emulator", Presets.Yellow, 3)
        yOffset += 40
        DrawString(leftColumnX, yOffset, "Press '6' to load another cartridge", Presets.Yellow, 3)

        If GetKey(Key.K5).Pressed Then
            m_showKeyboardMapping = False
        ElseIf GetKey(Key.K6).Pressed Then
            Return OnUserCreate()
        ElseIf GetKey(Key.ESCAPE).Pressed Then
            Return False
        End If
        Return True
    End Function

    ''' <summary>
    ''' Handles the main emulator screen logic including cycle execution and rendering.
    ''' </summary>
    ''' <param name="elapsedTime">Time elapsed since the last frame in seconds.</param>
    Private Sub HandleEmulatorScreen(elapsedTime As Single)
        Const CYCLE_TARGET As Single = 1.0F / 720.0F
        Const FRAME_DELAY As Single = 1.0F / 60.0F

        If GetKey(Key.K5).Pressed Then
            m_showKeyboardMapping = True
            Exit Sub
        ElseIf GetKey(Key.K6).Pressed Then
            m_machine = New Chip8Machine(m_chip8FileName)
            _cycleTimer = 0.0F
            _frameTimer = 0.0F
            Exit Sub
        End If

        For Each key In m_availableKeys
            If GetKey(key).Pressed Then m_machine.PushKey(key)
            If GetKey(key).Released Then m_machine.ReleaseKey(key)
        Next key

        _cycleTimer += elapsedTime
        While _cycleTimer > CYCLE_TARGET
            m_machine.EmulateCycle()
            If m_machine.DelayTimer > 0 Then m_machine.DelayTimer -= CByte(1)
            If m_machine.SoundTimer > 0 Then m_machine.SoundTimer -= CByte(1)
            _cycleTimer -= CYCLE_TARGET
        End While

        m_soundProcessor.SoundTimer = m_machine.SoundTimer
        _frameTimer += elapsedTime
        If _frameTimer >= FRAME_DELAY Then _frameTimer -= FRAME_DELAY

        Clear()
        For y = 0 To Chip8Machine.HEIGHT - 1
            For x = 0 To Chip8Machine.WIDTH - 1
                Dim sprPosX = x * SPRITE_SCALE
                Dim sprPosY = y * SPRITE_SCALE
                If m_machine.Display(x, y) = 1 Then
                    DrawSprite(sprPosX, sprPosY, m_foreImage)
                Else
                    DrawSprite(sprPosX, sprPosY, m_backImage)
                End If
            Next
        Next

        Const INFO_PROMPT = "Press '5' for keyboard mapping, '6' to reload cartridge, and ESC to exit emulator."
        DrawString(5, VIEWPORT_HEIGHT - 22, INFO_PROMPT, Presets.White, 2)
    End Sub

    ''' <summary>
    ''' Disposes of all managed resources used by the emulator.
    ''' </summary>
    Public Sub DisposeResources()
        m_soundProcessor?.Dispose()
        m_machine?.Dispose()
    End Sub

    ''' <summary>
    ''' Entry point for the application. Initializes and starts the emulator.
    ''' </summary>
    Friend Shared Sub Main()
        Application.EnableVisualStyles()
        With New Program
            Try
                If .Construct(VIEWPORT_WIDTH, VIEWPORT_HEIGHT, fullScreen:=True) Then .Start()
            Finally
                .DisposeResources()
            End Try
        End With
    End Sub
End Class
