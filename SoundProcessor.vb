Imports System.Windows.Forms
Imports System.Runtime.InteropServices
Imports System.Threading

''' <summary>
''' Sound processor for CHIP-8 emulator that generates audio using Windows Multimedia API.
''' </summary>
Public NotInheritable Class SoundProcessor
    Implements IDisposable

    ''' <summary>
    ''' Audio sample rate in Hz (44.1 kHz).
    ''' </summary>
    Private Const SAMPLE_RATE As Integer = 44100

    ''' <summary>
    ''' Frequency of the square wave tone in Hz (440 Hz = A4).
    ''' </summary>
    Private Const FREQUENCY As Integer = 440

    ''' <summary>
    ''' Amplitude of the generated sound (0.0 to 1.0).
    ''' </summary>
    Private Const AMPLITUDE As Double = 0.3

    ''' <summary>
    ''' Flag indicating whether sound is currently playing.
    ''' </summary>
    Private _isPlaying As Boolean = False

    ''' <summary>
    ''' Thread responsible for playing sound continuously.
    ''' </summary>
    Private _playThread As Thread = Nothing

    ''' <summary>
    ''' Handle for the Windows wave output device.
    ''' </summary>
    Private _waveOutHandle As IntPtr = IntPtr.Zero

    ''' <summary>
    ''' Opens a wave output device for audio playback.
    ''' </summary>
    Private Declare Auto Function waveOutOpen Lib "winmm.dll" _
        (ByRef hWaveOut As IntPtr, uDeviceID As Integer, ByRef lpFormat As WAVEFORMATEX,
         dwCallback As IntPtr, dwInstance As IntPtr, dwFlags As Integer) As Integer

    ''' <summary>
    ''' Writes audio data to the wave output device.
    ''' </summary>
    Private Declare Auto Function waveOutWrite Lib "winmm.dll" _
        (hWaveOut As IntPtr, ByRef pWaveHdr As WAVEHDR, uSize As Integer) As Integer

    ''' <summary>
    ''' Closes the wave output device.
    ''' </summary>
    Private Declare Auto Function waveOutClose Lib "winmm.dll" _
        (hWaveOut As IntPtr) As Integer

    ''' <summary>
    ''' Prepares a wave header for playback.
    ''' </summary>
    Private Declare Auto Function waveOutPrepareHeader Lib "winmm.dll" _
        (hWaveOut As IntPtr, ByRef pWaveHdr As WAVEHDR, uSize As Integer) As Integer

    ''' <summary>
    ''' Cleans up a wave header after playback.
    ''' </summary>
    Private Declare Auto Function waveOutUnprepareHeader Lib "winmm.dll" _
        (hWaveOut As IntPtr, ByRef pWaveHdr As WAVEHDR, uSize As Integer) As Integer

    ''' <summary>
    ''' Structure defining the waveform audio format.
    ''' </summary>
    <StructLayout(LayoutKind.Sequential)>
    Private Structure WAVEFORMATEX
        Public wFormatTag As Short
        Public nChannels As Short
        Public nSamplesPerSec As Integer
        Public nAvgBytesPerSec As Integer
        Public nBlockAlign As Short
        Public wBitsPerSample As Short
        Public cbSize As Short
    End Structure

    ''' <summary>
    ''' Structure defining a wave header for audio buffer management.
    ''' </summary>
    <StructLayout(LayoutKind.Sequential)>
    Private Structure WAVEHDR
        Public lpData As IntPtr
        Public dwBufferLength As Integer
        Public dwBytesRecorded As Integer
        Public dwUser As IntPtr
        Public dwFlags As Integer
        Public dwLoops As Integer
        Public lpNext As IntPtr
        Public reserved As IntPtr
    End Structure

    ''' <summary>
    ''' Flag indicating whether the object has been disposed.
    ''' </summary>
    Private disposedValue As Boolean

    ''' <summary>
    ''' Initializes a new instance of the <see cref="SoundProcessor"/> class.
    ''' </summary>
    Public Sub New()
        InitializeAudio()
    End Sub

    ''' <summary>
    ''' Initializes the audio output device using Windows Multimedia API.
    ''' </summary>
    Private Sub InitializeAudio()
        Dim waveFormat As New WAVEFORMATEX With {
            .wFormatTag = 1,
            .nChannels = 1,
            .nSamplesPerSec = SAMPLE_RATE,
            .wBitsPerSample = 16
        }
        With waveFormat
            .nBlockAlign = CShort(.nChannels * .wBitsPerSample \ 8)
            .nAvgBytesPerSec = .nSamplesPerSec * .nBlockAlign
            .cbSize = 0
        End With

        Dim result As Integer = waveOutOpen(
            _waveOutHandle, -1, waveFormat, IntPtr.Zero, IntPtr.Zero, 0)
        If result <> 0 Then _waveOutHandle = IntPtr.Zero
    End Sub

    ''' <summary>
    ''' Gets or sets the sound timer value. When set to a non-zero value, sound plays.
    ''' </summary>
    Public Property SoundTimer As Byte
        Get
            Return If(_isPlaying, CByte(1), CByte(0))
        End Get
        Set(value As Byte)
            If value > 0 AndAlso Not _isPlaying Then
                StartSound()
            ElseIf value = 0 AndAlso _isPlaying Then
                StopSound()
            End If
        End Set
    End Property

    ''' <summary>
    ''' Starts the sound playback in a background thread.
    ''' </summary>
    Private Sub StartSound()
        If _waveOutHandle = IntPtr.Zero Then Return

        _isPlaying = True
        _playThread = New Thread(AddressOf PlaySoundLoop) With {.IsBackground = True}
        _playThread.Start()
    End Sub

    ''' <summary>
    ''' Stops the sound playback and waits for the playback thread to exit.
    ''' </summary>
    Private Sub StopSound()
        _isPlaying = False
        If _playThread IsNot Nothing AndAlso _playThread.IsAlive Then
            _playThread.Join(100)
            _playThread = Nothing
        End If
    End Sub

    ''' <summary>
    ''' Main sound playback loop that continuously writes audio data to the output device.
    ''' </summary>
    Private Sub PlaySoundLoop()
        Dim bufferSize As Integer = SAMPLE_RATE \ 10
        Dim buffer(bufferSize - 1) As Byte
        Dim waveHeader As New WAVEHDR()

        GenerateSquareWave(buffer)
        Dim gcHandle As GCHandle = GCHandle.Alloc(buffer, GCHandleType.Pinned)
        waveHeader.lpData = gcHandle.AddrOfPinnedObject()
        waveHeader.dwBufferLength = bufferSize
        waveHeader.dwFlags = 0

        Try
            Dim ret As Integer
            While _isPlaying
                ret = waveOutPrepareHeader(_waveOutHandle, waveHeader, Marshal.SizeOf(waveHeader))
                ret = waveOutWrite(_waveOutHandle, waveHeader, Marshal.SizeOf(waveHeader))
                Thread.Sleep(100)
                ret = waveOutUnprepareHeader(_waveOutHandle, waveHeader, Marshal.SizeOf(waveHeader))
            End While
            ArgumentOutOfRangeException.ThrowIfNotEqual(ret, 0, NameOf(ret))
        Catch ex As Exception
            MessageBox.Show($"Error playing sound: {ex.Message}", "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            gcHandle.Free()
        End Try

        _isPlaying = False
    End Sub

    ''' <summary>
    ''' Generates a square wave audio buffer with the specified frequency and amplitude.
    ''' </summary>
    ''' <param name="buffer">The buffer to fill with audio data.</param>
    Private Shared Sub GenerateSquareWave(ByRef buffer As Byte())
        Dim samples As Integer = buffer.Length \ 2
        Dim period As Double = SAMPLE_RATE / FREQUENCY
        Dim halfPeriod As Integer = CInt(Math.Floor(period / 2))

        For i = 0 To samples - 1
            Dim sampleValue As Short = If(i Mod CInt(period) < halfPeriod, CShort(Short.MaxValue * AMPLITUDE), CShort(-Short.MaxValue * AMPLITUDE))
            Dim bytes As Byte() = BitConverter.GetBytes(sampleValue)
            buffer(i * 2) = bytes(0)
            buffer(i * 2 + 1) = bytes(1)
        Next
    End Sub

    ''' <summary>
    ''' Releases the managed and unmanaged resources used by the sound processor.
    ''' </summary>
    ''' <param name="disposing">True if called from Dispose(), False if called from finalizer.</param>
    Private Sub Dispose(disposing As Boolean)
        If Not disposedValue Then
            If disposing Then
                StopSound()
            End If

            Try
                If _waveOutHandle <> IntPtr.Zero Then
                    Dim ret = waveOutClose(_waveOutHandle)
                    _waveOutHandle = IntPtr.Zero
                    ArgumentOutOfRangeException.ThrowIfNotEqual(ret, 0, NameOf(ret))
                End If
            Catch ex As Exception
                MessageBox.Show($"Error disposing of processor: {ex.Message}", "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error)
                _waveOutHandle = IntPtr.Zero
            End Try
            disposedValue = True
        End If
    End Sub

    ''' <summary>
    ''' Releases all resources used by the sound processor.
    ''' </summary>
    Public Sub Dispose() Implements IDisposable.Dispose
        Dispose(disposing:=True)
        GC.SuppressFinalize(Me)
    End Sub
End Class