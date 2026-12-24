<Serializable()> _
Public Class UserInfo
    Public EmpID As Integer
    Public EmpCode As String
    Public FullName As String
    Public RoleCd As String
    Public BranchID As Integer
    Public BranchName As String

    Public ReadOnly Property IsManager() As Boolean
        Get
            Return RoleCd = "M" Or RoleCd = "A"
        End Get
    End Property
End Class
