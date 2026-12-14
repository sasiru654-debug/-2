Option Strict On
Option Explicit On

Imports System
Imports System.Runtime.InteropServices
Imports System.Text

Namespace Infrastructure

    ''' <summary>
    ''' Windows DPAPI (crypt32.dll CryptProtectData / CryptUnprotectData) の直接呼び出し。
    ''' 外部 NuGet 不要で PowerShell 版 ProtectedData(CurrentUser) とバイト単位で 100% 互換。
    ''' </summary>
    Public NotInheritable Class DpapiHelper
        Private Sub New()
        End Sub

        Private Const CRYPTPROTECT_UI_FORBIDDEN As Integer = &H1

        <StructLayout(LayoutKind.Sequential, CharSet:=CharSet.Unicode)>
        Private Structure DATA_BLOB
            Public cbData As Integer
            Public pbData As IntPtr
        End Structure

        <DllImport("crypt32.dll", SetLastError:=True, CharSet:=CharSet.Unicode)>
        Private Shared Function CryptProtectData(
            ByRef pDataIn As DATA_BLOB,
            szDataDescr As String,
            ByRef pOptionalEntropy As DATA_BLOB,
            pvReserved As IntPtr,
            pPromptStruct As IntPtr,
            dwFlags As Integer,
            ByRef pDataOut As DATA_BLOB) As Boolean
        End Function

        <DllImport("crypt32.dll", SetLastError:=True, CharSet:=CharSet.Unicode)>
        Private Shared Function CryptUnprotectData(
            ByRef pDataIn As DATA_BLOB,
            ByRef ppszDataDescr As IntPtr,
            ByRef pOptionalEntropy As DATA_BLOB,
            pvReserved As IntPtr,
            pPromptStruct As IntPtr,
            dwFlags As Integer,
            ByRef pDataOut As DATA_BLOB) As Boolean
        End Function

        <DllImport("kernel32.dll", SetLastError:=True)>
        Private Shared Function LocalFree(hMem As IntPtr) As IntPtr
        End Function

        Public Shared Function ProtectCurrentUser(plainBytes As Byte(), entropyBytes As Byte()) As Byte()
            If plainBytes Is Nothing Then Throw New ArgumentNullException(NameOf(plainBytes))
            Dim dataIn As New DATA_BLOB()
            Dim entropy As New DATA_BLOB()
            Dim dataOut As New DATA_BLOB()

            Try
                dataIn = CreateBlob(plainBytes)
                If entropyBytes IsNot Nothing AndAlso entropyBytes.Length > 0 Then
                    entropy = CreateBlob(entropyBytes)
                End If

                Dim ok As Boolean = CryptProtectData(dataIn, Nothing, entropy, IntPtr.Zero, IntPtr.Zero, CRYPTPROTECT_UI_FORBIDDEN, dataOut)
                If Not ok Then
                    Throw New InvalidOperationException("DPAPI CryptProtectData failed. Win32Error=" & Marshal.GetLastWin32Error().ToString())
                End If

                Dim result(dataOut.cbData - 1) As Byte
                Marshal.Copy(dataOut.pbData, result, 0, dataOut.cbData)
                Return result
            Finally
                FreeManagedBlob(dataIn)
                FreeManagedBlob(entropy)
                If dataOut.pbData <> IntPtr.Zero Then
                    LocalFree(dataOut.pbData)
                End If
            End Try
        End Function

        Public Shared Function UnprotectCurrentUser(cipherBytes As Byte(), entropyBytes As Byte()) As Byte()
            If cipherBytes Is Nothing Then Throw New ArgumentNullException(NameOf(cipherBytes))
            Dim dataIn As New DATA_BLOB()
            Dim entropy As New DATA_BLOB()
            Dim dataOut As New DATA_BLOB()
            Dim descPtr As IntPtr = IntPtr.Zero

            Try
                dataIn = CreateBlob(cipherBytes)
                If entropyBytes IsNot Nothing AndAlso entropyBytes.Length > 0 Then
                    entropy = CreateBlob(entropyBytes)
                End If

                Dim ok As Boolean = CryptUnprotectData(dataIn, descPtr, entropy, IntPtr.Zero, IntPtr.Zero, CRYPTPROTECT_UI_FORBIDDEN, dataOut)
                If Not ok Then
                    Throw New InvalidOperationException("DPAPI CryptUnprotectData failed. Win32Error=" & Marshal.GetLastWin32Error().ToString())
                End If

                Dim result(dataOut.cbData - 1) As Byte
                Marshal.Copy(dataOut.pbData, result, 0, dataOut.cbData)
                Return result
            Finally
                FreeManagedBlob(dataIn)
                FreeManagedBlob(entropy)
                If descPtr <> IntPtr.Zero Then LocalFree(descPtr)
                If dataOut.pbData <> IntPtr.Zero Then LocalFree(dataOut.pbData)
            End Try
        End Function

        Private Shared Function CreateBlob(bytes As Byte()) As DATA_BLOB
            Dim blob As New DATA_BLOB()
            If bytes Is Nothing OrElse bytes.Length = 0 Then Return blob
            blob.cbData = bytes.Length
            blob.pbData = Marshal.AllocHGlobal(bytes.Length)
            Marshal.Copy(bytes, 0, blob.pbData, bytes.Length)
            Return blob
        End Function

        Private Shared Sub FreeManagedBlob(ByRef blob As DATA_BLOB)
            If blob.pbData <> IntPtr.Zero Then
                Marshal.FreeHGlobal(blob.pbData)
                blob.pbData = IntPtr.Zero
                blob.cbData = 0
            End If
        End Sub
    End Class

End Namespace
