<Serializable()> _
Public Class CustomerInfo
    Public CustomerID As Integer
    Public CustNo As String
    Public CustName As String
    Public OnHold As Boolean

    Public Shared Function Load(ByVal id As Integer) As CustomerInfo
        Dim dt As DataTable = DB.GetTable("usp_Customer_Get", "@CustomerID", id)
        If dt.Rows.Count = 0 Then Return Nothing
        Dim c As New CustomerInfo
        c.CustomerID = id
        c.CustNo = dt.Rows(0)("CustNo")
        c.CustName = dt.Rows(0)("CustName")
        c.OnHold = (dt.Rows(0)("StatusCd").ToString() = "H")
        Return c
    End Function
End Class
