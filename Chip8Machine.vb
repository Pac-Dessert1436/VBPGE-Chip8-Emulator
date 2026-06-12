Imports System.IO
Imports System.Windows.Forms
Imports VbPixelGameEngine.PixelGameEngine

''' <summary>
''' Implements a complete CHIP-8 virtual machine with full instruction set support.
''' </summary>
Public NotInheritable Class Chip8Machine
    Implements IDisposable

    ''' <summary>
    ''' Width of the CHIP-8 display in pixels.
    ''' </summary>
    Public Const WIDTH As Integer = 64

    ''' <summary>
    ''' Height of the CHIP-8 display in pixels.
    ''' </summary>
    Public Const HEIGHT As Integer = 32

    ''' <summary>
    ''' The value of the hexadecimal character 'F' in decimal.
    ''' </summary>
    Private Const vF As Integer = &HF
    Private Const ZERO As Byte = 0
    Private Const ONE As Byte = 1

    Private ReadOnly m_rng As New Random
    Private ReadOnly m_filename As String
    Private ReadOnly m_ram(&HFFF) As Byte
    Private ReadOnly m_registers(&HF) As Byte
    Private m_idxRegister As UShort
    Private m_programCounter As UShort
    Private m_stackPointer As Byte
    Private ReadOnly m_stack(&HF) As UShort

    ''' <summary>
    ''' The CHIP-8 display buffer (WIDTHxHEIGHT pixels).
    ''' </summary>
    Public Display(WIDTH - 1, HEIGHT - 1) As Integer

    ''' <summary>
    ''' The CHIP-8 keypad state (16 keys).
    ''' </summary>
    Public Keys(&HF) As Boolean

    ''' <summary>
    ''' The CHIP-8 sound timer, which decrements at 60Hz when non-zero.
    ''' </summary>
    Public Property SoundTimer As Byte

    ''' <summary>
    ''' The CHIP-8 delay timer, which decrements at 60Hz when non-zero.
    ''' </summary>
    Public Property DelayTimer As Byte

    ''' <summary>
    ''' Event triggered when the machine is halted.
    ''' </summary>
    Private Event Halt()
    Private disposedValue As Boolean

    ''' <summary>
    ''' Processes a key press event.
    ''' </summary>
    ''' <param name="key">The keyboard key that was pressed.</param>
    Public Sub PushKey(key As Key)
        Select Case key
            Case Key.K1 : Keys(&H1) = True
            Case Key.K2 : Keys(&H2) = True
            Case Key.K3 : Keys(&H3) = True
            Case Key.K4 : Keys(&HC) = True
            Case Key.Q : Keys(&H4) = True
            Case Key.W : Keys(&H5) = True
            Case Key.E : Keys(&H6) = True
            Case Key.R : Keys(&HD) = True
            Case Key.A : Keys(&H7) = True
            Case Key.S : Keys(&H8) = True
            Case Key.D : Keys(&H9) = True
            Case Key.F : Keys(&HE) = True
            Case Key.Z : Keys(&HA) = True
            Case Key.X : Keys(&H0) = True
            Case Key.C : Keys(&HB) = True
            Case Key.V : Keys(&HF) = True
            Case Else
        End Select
    End Sub

    ''' <summary>
    ''' Processes a key release event.
    ''' </summary>
    ''' <param name="key">The keyboard key that was released.</param>
    Public Sub ReleaseKey(key As Key)
        Select Case key
            Case Key.K1 : Keys(&H1) = False
            Case Key.K2 : Keys(&H2) = False
            Case Key.K3 : Keys(&H3) = False
            Case Key.K4 : Keys(&HC) = False
            Case Key.Q : Keys(&H4) = False
            Case Key.W : Keys(&H5) = False
            Case Key.E : Keys(&H6) = False
            Case Key.R : Keys(&HD) = False
            Case Key.A : Keys(&H7) = False
            Case Key.S : Keys(&H8) = False
            Case Key.D : Keys(&H9) = False
            Case Key.F : Keys(&HE) = False
            Case Key.Z : Keys(&HA) = False
            Case Key.X : Keys(&H0) = False
            Case Key.C : Keys(&HB) = False
            Case Key.V : Keys(&HF) = False
            Case Else
        End Select
    End Sub

    ''' <summary>
    ''' Clears the CHIP-8 display buffer by setting all pixels to 0 (OFF).
    ''' </summary>
    Private Sub ClearEmulatorScreen()
        For x As Integer = 0 To WIDTH - 1
            For y As Integer = 0 To HEIGHT - 1
                Display(x, y) = 0
            Next y
        Next x
    End Sub

    ''' <summary>
    ''' Executes one cycle of the CHIP-8 virtual machine. Fetches, decodes, and executes
    ''' the next instruction.
    ''' </summary>
    Public Sub EmulateCycle()
        Dim b1 = m_ram(m_programCounter)
        Dim nn = m_ram(m_programCounter + 1) ' b2

        Dim n1 = m_ram(m_programCounter) \ 16
        Dim n2 = m_ram(m_programCounter) And &HF
        Dim n3 = m_ram(m_programCounter + 1) \ 16
        Dim n4 = m_ram(m_programCounter + 1) And &HF

        Dim addr = CUShort(n2 * 256 + n3 * 16 + n4)

        Select Case n1
            Case &H0
                Select Case n3
                    Case &HC ' Scroll down N lines (Schip)
                        RaiseEvent Halt()
                    Case &HE
                        Select Case n4
                            Case &H0 ' Erase the screen.
                                ClearEmulatorScreen()
                                m_programCounter += CByte(2)
                            Case &HE ' Return from a CHIP-8 sub-routine
                                m_stackPointer -= CByte(1)
                                m_programCounter = m_stack(m_stackPointer)
                                m_programCounter += CByte(2)
                            Case Else
                                RaiseEvent Halt()
                        End Select
                    Case &HF
                        Select Case n4
                            Case &HB ' Scroll 4 pixels right (Schip)
                                RaiseEvent Halt()
                            Case &HC ' Scroll 4 pixels left (Schip)
                                RaiseEvent Halt()
                            Case &HD ' Quit the emulator
                                RaiseEvent Halt()
                            Case &HE ' Set CHIP-8 graphics mode (Schip)
                                RaiseEvent Halt()
                            Case &HF ' Set SCHIP graphics mode (Schip)
                                RaiseEvent Halt()
                            Case Else
                                RaiseEvent Halt()
                        End Select
                    Case Else
                        RaiseEvent Halt()
                End Select
            Case &H1 ' Jump to NNN
                m_programCounter = addr
            Case &H2 ' Call CHIP-8 sub-routine at NNN (16 successive calls max)
                m_stack(m_stackPointer) = m_programCounter
                m_stackPointer += CByte(1)
                m_programCounter = addr
            Case &H3 ' Skip next instruction if VX = KK
                m_programCounter += If(m_registers(n2) = nn, CByte(4), CByte(2))
            Case &H4 ' Skip next instruction if VX <> KK
                m_programCounter += If(Not m_registers(n2) = nn, CByte(4), CByte(2))
            Case &H5 ' Skip next instruction if VX = VY
                m_programCounter += If(m_registers(n2) = m_registers(n3), CByte(4), CByte(2))
            Case &H6 ' VX = KK
                m_registers(n2) = nn
                m_programCounter += CByte(2)
            Case &H7 ' VX = VX + KK
                m_registers(n2) = CByte((CInt(m_registers(n2)) + nn) And &HFF)
                m_programCounter += CByte(2)
            Case &H8
                Select Case n4
                    Case &H0 ' VX = VY
                        m_registers(n2) = m_registers(n3)
                        m_programCounter += CByte(2)
                    Case &H1 ' VX = VX OR VY
                        m_registers(n2) = m_registers(n2) Or m_registers(n3)
                        m_registers(vF) = ZERO
                        m_programCounter += CByte(2)
                    Case &H2 ' VX = VX AND VY
                        m_registers(n2) = m_registers(n2) And m_registers(n3)
                        m_registers(vF) = ZERO
                        m_programCounter += CByte(2)
                    Case &H3 ' VX = VX XOR VY
                        m_registers(n2) = m_registers(n2) Xor m_registers(n3)
                        m_registers(vF) = ZERO
                        m_programCounter += CByte(2)
                    Case &H4 ' VX = VX + VY, VF = carry
                        Dim tmp = CInt(m_registers(n2)) + m_registers(n3)
                        m_registers(n2) = CByte(tmp And &HFF)
                        m_registers(vF) = If(tmp > &HFF, ONE, ZERO)
                        m_programCounter += CByte(2)
                    Case &H5 ' VX = VX - VY, VF = not borrow
                        Dim flag = m_registers(n2) >= m_registers(n3)
                        Dim tmp = CInt(m_registers(n2)) - m_registers(n3)
                        m_registers(n2) = CByte(tmp And &HFF)
                        m_registers(vF) = If(flag, ONE, ZERO)
                        m_programCounter += CByte(2)
                    Case &H6 ' VX = VX SHR 1 (VX=VX/2), VF = carry
                        Dim flag = (m_registers(n2) And 1) > 0
                        m_registers(n2) = m_registers(n3) >> 1
                        'Registers(n2) = Registers(n2) >> 1
                        m_registers(vF) = If(flag, ONE, ZERO)
                        m_programCounter += CByte(2)
                    Case &H7 ' VX = VY - VX, VF = not borrow
                        Dim flag = m_registers(n3) >= m_registers(n2)
                        Dim tmp = CInt(m_registers(n3)) - m_registers(n2)
                        m_registers(n2) = CByte(tmp And &HFF)
                        m_registers(vF) = If(flag, ONE, ZERO)
                        m_programCounter += CByte(2)
                    Case &HE ' VX = VX SHL 1 (VX=VX*2), VF = carry
                        Dim flag = (m_registers(n3) And &H80) > 0
                        Dim tmp = (m_registers(n3) << 1)
                        m_registers(n2) = CByte(tmp And &HFF)
                        m_registers(vF) = If(flag, ONE, ZERO)
                        m_programCounter += CByte(2)
                    Case Else
                        RaiseEvent Halt()
                End Select
            Case &H9 ' Skip next instruction if VX != VY
                m_programCounter += If(Not m_registers(n2) = m_registers(n3), CByte(4), CByte(2))
            Case &HA ' I = NNN
                m_idxRegister = addr
                m_programCounter += CByte(2)
            Case &HB ' Jump to NNN + V0
                m_programCounter = addr + m_registers(0)
            Case &HC ' VX = Random number and KK
                Dim random = CByte(m_rng.Next(0, 255))
                m_registers(n2) = nn And random
                m_programCounter += CByte(2)
            Case &HD
                Dim nibble = n4
                m_registers(vF) = 0
                For ypos = 0 To nibble - 1
                    Dim memoryY = (m_registers(n3) + ypos) Mod WIDTH
                    Dim line = m_ram(m_idxRegister + ypos)
                    For xpos = 0 To 7
                        Dim memoryX = (m_registers(n2) + xpos) Mod WIDTH
                        Dim active = ((line >> (7 - xpos)) And 1) <> 0
                        If active Then
                            Display(memoryX Mod WIDTH, memoryY Mod HEIGHT) =
                                Display(memoryX Mod WIDTH, memoryY Mod HEIGHT) Xor 1
                            If Display(memoryX Mod WIDTH, memoryY Mod HEIGHT) = 0 Then
                                m_registers(vF) = 1
                            End If
                        End If
                    Next
                Next
                m_programCounter += CByte(2)
            Case &HE
                Select Case n3
                    Case &H9 ' Skip next instruction if key VX pressed... ? 9E?
                        m_programCounter += If(Keys(m_registers(n2)), CByte(4), CByte(2))
                    Case &HA ' Skip next instruction if key VX not pressed... ? A1?
                        m_programCounter += If(Not Keys(m_registers(n2)), CByte(4), CByte(2))
                    Case Else
                        RaiseEvent Halt()
                End Select
            Case &HF
                Select Case n3
                    Case &H0
                        Select Case n4
                            Case &H7 ' VX = Delay timer
                                m_registers(n2) = DelayTimer
                                m_programCounter += CByte(2)
                            Case &HA ' Waits a keypress and stores it in VX
                                For index = 0 To 15
                                    If Keys(index) Then
                                        m_registers(n2) = CByte(index)
                                        m_programCounter += CByte(2)
                                        Exit For
                                    End If
                                Next
                            Case Else
                                RaiseEvent Halt()
                        End Select
                    Case &H1
                        Select Case n4
                            Case &H5 ' Delay timer = VX
                                DelayTimer = m_registers(n2)
                                m_programCounter += CByte(2)
                            Case &H8 ' Sound timer = VX
                                SoundTimer = m_registers(n2)
                                m_programCounter += CByte(2)
                            Case &HE ' i = i + VX
                                m_idxRegister += m_registers(n2)
                                m_programCounter += CByte(2)
                            Case Else
                                RaiseEvent Halt()
                        End Select
                    Case &H2 ' I points to the 4x5 font sprite of hex char in VX
                        Select Case n4
                            Case &H9
                                Select Case m_registers(n2)
                                    Case 0 : m_idxRegister = 0
                                    Case 1 : m_idxRegister = 5
                                    Case 2 : m_idxRegister = 10
                                    Case 3 : m_idxRegister = 15
                                    Case 4 : m_idxRegister = 20
                                    Case 5 : m_idxRegister = 25
                                    Case 6 : m_idxRegister = 30
                                    Case 7 : m_idxRegister = 35
                                    Case 8 : m_idxRegister = 40
                                    Case 9 : m_idxRegister = 45
                                    Case &HA : m_idxRegister = 50
                                    Case &HB : m_idxRegister = 55
                                    Case &HC : m_idxRegister = 60
                                    Case &HD : m_idxRegister = 65
                                    Case &HE : m_idxRegister = 70
                                    Case &HF : m_idxRegister = 75
                                End Select
                                m_programCounter += CByte(2)
                            Case Else
                                RaiseEvent Halt()
                        End Select
                    Case &H3 ' Store BCD representation of VX in M(I)...M(I+2)
                        Select Case n4
                            Case &H3
                                m_ram(m_idxRegister) = m_registers(n2) \ CByte(100)
                                m_ram(m_idxRegister + 1) = (m_registers(n2) \ CByte(10)) Mod CByte(10)
                                m_ram(m_idxRegister + 2) = (m_registers(n2) Mod CByte(100)) Mod CByte(10)
                                m_programCounter += CByte(2)
                            Case Else
                                RaiseEvent Halt()
                        End Select
                    Case &H5 ' Save V0...VX in memory starting at M(I)
                        Select Case n4
                            Case &H5
                                For a = m_idxRegister To m_idxRegister + n2
                                    m_ram(a) = m_registers(a - m_idxRegister)
                                Next
                                m_programCounter += CByte(2)
                            Case Else
                                RaiseEvent Halt()
                        End Select
                    Case &H6 ' Load V0...VX from memory starting at M(I)
                        Select Case n4
                            Case &H5
                                For a = m_idxRegister To m_idxRegister + n2
                                    m_registers(a - m_idxRegister) = m_ram(a)
                                Next
                                m_programCounter += CByte(2)
                            Case Else
                                RaiseEvent Halt()
                        End Select
                    Case &H7 ' Save V0...VX (X<8) in the HP48 flats (Schip)
                        RaiseEvent Halt()
                    Case &H8 ' Load V0...VX (X<8) from the HP48 flags (Schip)
                        RaiseEvent Halt()
                    Case Else
                        RaiseEvent Halt()
                End Select
            Case Else
                RaiseEvent Halt()
        End Select
    End Sub

    ''' <summary>
    ''' Initializes a new instance of the <see cref="Chip8Machine"/> class.
    ''' </summary>
    ''' <param name="chip8FileName">The path to the CHIP-8 ROM file.</param>
    ''' <exception cref="ArgumentException">Thrown when the ROM file path is invalid.</exception>
    Public Sub New(chip8FileName As String)
        AddHandler Halt, AddressOf OnHalt

        If String.IsNullOrWhiteSpace(chip8FileName) Then
            Throw New ArgumentException("ROM file path cannot be empty.", NameOf(chip8FileName))
        End If

        m_programCounter = &H200
        m_idxRegister = 0
        m_stackPointer = 0
        SoundTimer = 0
        DelayTimer = 0
        ClearEmulatorScreen()

        For a = 0 To &HF
            m_stack(a) = 0
            m_registers(a) = 0
            Keys(a) = False
        Next
        Dim characters As Byte() = {&HF0, &H90, &H90, &H90, &HF0,
                                    &H20, &H60, &H20, &H20, &H70,
                                    &HF0, &H10, &HF0, &H80, &HF0,
                                    &HF0, &H10, &HF0, &H10, &HF0,
                                    &H90, &H90, &HF0, &H10, &H10,
                                    &HF0, &H80, &HF0, &H10, &HF0,
                                    &HF0, &H80, &HF0, &H90, &HF0,
                                    &HF0, &H10, &H20, &H40, &H40,
                                    &HF0, &H90, &HF0, &H90, &HF0,
                                    &HF0, &H90, &HF0, &H10, &HF0,
                                    &HF0, &H90, &HF0, &H90, &H90,
                                    &HE0, &H90, &HE0, &H90, &HE0,
                                    &HF0, &H80, &H80, &H80, &HF0,
                                    &HE0, &H90, &H90, &H90, &HE0,
                                    &HF0, &H80, &HF0, &H80, &HF0,
                                    &HF0, &H80, &HF0, &H80, &H80}
        For a = 0 To 79
            m_ram(a) = characters(a)
        Next
        m_filename = chip8FileName
        Using fs As New FileStream(m_filename, FileMode.Open, FileAccess.Read, FileShare.Read)
            fs.Seek(0, SeekOrigin.Begin)
            For a = 0 To fs.Length - 1
                m_ram(&H200 + CInt(a)) = CByte(fs.ReadByte)
            Next
        End Using
    End Sub

    ''' <summary>
    ''' Handles the <see cref="Halt"/> event, displaying a message box with the program counter.
    ''' </summary>
    Private Sub OnHalt()
        MessageBox.Show($"Emulator halted at Program Counter: {m_programCounter:X4}",
                        "CHIP-8 Emulator Halt", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    ''' <summary>
    ''' Releases the managed resources used by the CHIP-8 machine.
    ''' </summary>
    ''' <param name="disposing">True if called from Dispose(), False if called from finalizer.</param>
    Private Sub Dispose(disposing As Boolean)
        If Not disposedValue Then
            If disposing Then
                RemoveHandler Halt, AddressOf OnHalt
            End If

            disposedValue = True
        End If
    End Sub

    ''' <summary>
    ''' Releases all resources used by the CHIP-8 machine.
    ''' </summary>
    Public Sub Dispose() Implements IDisposable.Dispose
        Dispose(disposing:=True)
        GC.SuppressFinalize(Me)
    End Sub
End Class