<Serializable()> _
Public Class RentalCart
    Public CustomerID As Integer
    Public CustName As String
    Public BranchID As Integer
    Public StartDate As Date
    Public DueDate As Date
    Public PONumber As String
    Public Notes As String
    Public Items As New List(Of CartItem)
End Class

<Serializable()> _
Public Class CartItem
    Private _EquipmentID As Integer
    Private _Descr As String
    Private _Qty As Integer
    Private _DailyRate As Decimal
    Private _WeeklyRate As Decimal
    Private _Amt As Decimal

    Public Property EquipmentID() As Integer
        Get
            Return _EquipmentID
        End Get
        Set(ByVal value As Integer)
            _EquipmentID = value
        End Set
    End Property
    Public Property Descr() As String
        Get
            Return _Descr
        End Get
        Set(ByVal value As String)
            _Descr = value
        End Set
    End Property
    Public Property Qty() As Integer
        Get
            Return _Qty
        End Get
        Set(ByVal value As Integer)
            _Qty = value
        End Set
    End Property
    Public Property DailyRate() As Decimal
        Get
            Return _DailyRate
        End Get
        Set(ByVal value As Decimal)
            _DailyRate = value
        End Set
    End Property
    Public Property WeeklyRate() As Decimal
        Get
            Return _WeeklyRate
        End Get
        Set(ByVal value As Decimal)
            _WeeklyRate = value
        End Set
    End Property
    Public Property Amt() As Decimal
        Get
            Return _Amt
        End Get
        Set(ByVal value As Decimal)
            _Amt = value
        End Set
    End Property
End Class
