using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Abstract
{
    public interface IContactFormService
    {
        Task<List<ContactForm>> GetAll();
        int InsertContactForm(ContactForm contactForm);
        int CountContactForm(ContactForm contactForm);
        Task<ContactForm?> GetById(int id);
        ContactForm? GetByIdNoAsync(int id);
        int Delete(ContactForm contactForm);



    }
}
