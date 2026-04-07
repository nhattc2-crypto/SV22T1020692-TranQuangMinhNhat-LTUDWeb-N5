using SV22T1020692.BusinessLayers;
using SV22T1020692.DataLayers.Interfaces;
using SV22T1020692.DataLayers.SQLServer;
using SV22T1020692.Models.Partner;


public class CustomerService
{
    private ICustomerRepository _repo;

    public CustomerService()
    {
        _repo = new CustomerRepository(Configuration.ConnectionString);
    }

    public CustomerService(ICustomerRepository repo)
    {
        _repo = new CustomerRepository(Configuration.ConnectionString);
    }

    public int Register(Customer data)
    {
        var exist = _repo.GetByEmail(data.Email);
        if (exist != null)
            return 0;

        return _repo.Add(data);
    }




    public Customer? Authorize(string email, string password)
    {
        return _repo.Authorize(email, password);
    }


    public Customer? GetById(int id)
    {
        return _repo. GetById(id);
    }

    public int Update(Customer data)
    {
        return _repo.Update(data);
    }


    public int ChangePassword(int id, string newPass)
    {
        return _repo.ChangePassword(id, newPass);
    }
}