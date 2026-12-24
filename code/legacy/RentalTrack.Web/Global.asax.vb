Public Class Global_asax
    Inherits System.Web.HttpApplication

    Sub Session_Start(ByVal sender As Object, ByVal e As EventArgs)
        Session("BranchID") = 0
        Session("RentalTab") = "R"
    End Sub
End Class
