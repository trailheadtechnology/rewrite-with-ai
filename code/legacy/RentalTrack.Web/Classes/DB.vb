Imports System.Data.SqlClient

Public Class DB

    Public Shared ReadOnly Property ConnStr() As String
        Get
            Return System.Configuration.ConfigurationManager.ConnectionStrings("RentalTrack").ConnectionString
        End Get
    End Property

    ' args are name, value, name, value ...
    Private Shared Function MakeCmd(ByVal cn As SqlConnection, ByVal proc As String, ByVal args() As Object) As SqlCommand
        Dim cmd As New SqlCommand(proc, cn)
        cmd.CommandType = CommandType.StoredProcedure
        Dim i As Integer
        For i = 0 To args.Length - 2 Step 2
            If args(i + 1) Is Nothing Then
                cmd.Parameters.AddWithValue(CStr(args(i)), DBNull.Value)
            Else
                cmd.Parameters.AddWithValue(CStr(args(i)), args(i + 1))
            End If
        Next
        Return cmd
    End Function

    Public Shared Function GetTable(ByVal proc As String, ByVal ParamArray args() As Object) As DataTable
        Return GetDataSet(proc, args).Tables(0)
    End Function

    Public Shared Function GetDataSet(ByVal proc As String, ByVal ParamArray args() As Object) As DataSet
        Dim ds As New DataSet
        Using cn As New SqlConnection(ConnStr)
            Dim da As New SqlDataAdapter(MakeCmd(cn, proc, args))
            da.Fill(ds)
        End Using
        Return ds
    End Function

    Public Shared Sub RunProc(ByVal proc As String, ByVal ParamArray args() As Object)
        Using cn As New SqlConnection(ConnStr)
            cn.Open()
            MakeCmd(cn, proc, args).ExecuteNonQuery()
        End Using
    End Sub

    Public Shared Function Scalar(ByVal proc As String, ByVal ParamArray args() As Object) As Object
        Using cn As New SqlConnection(ConnStr)
            cn.Open()
            Return MakeCmd(cn, proc, args).ExecuteScalar()
        End Using
    End Function

    Public Shared Function GetTableSql(ByVal sql As String) As DataTable
        Dim dt As New DataTable
        Using cn As New SqlConnection(ConnStr)
            Dim da As New SqlDataAdapter(sql, cn)
            da.Fill(dt)
        End Using
        Return dt
    End Function

    Public Shared Function ScalarSql(ByVal sql As String) As Object
        Using cn As New SqlConnection(ConnStr)
            cn.Open()
            Dim cmd As New SqlCommand(sql, cn)
            Return cmd.ExecuteScalar()
        End Using
    End Function

End Class
