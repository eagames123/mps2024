using Mps2024.Project.Business.Abstract;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.Business.Concrete
{
    public class ContactFormManager : IContactFormService
    {
        private readonly IContactFormDal _contactFormDal;

        public ContactFormManager(IContactFormDal contactFormDal)
        {
            _contactFormDal = contactFormDal;
        }

        public async Task<List<ContactForm>> GetAll()
        {
            return await _contactFormDal.GetAll();
        }

        public int InsertContactForm(ContactForm contactForm)
        {
            if (contactForm != null)
            {
                _contactFormDal.Add(contactForm);
                return 1;
            }
            else
            {
                return 0;
            }
        }

        public int CountContactForm(ContactForm contactForm)
        {
            return _contactFormDal.Count(contactForm);
        }

        public async Task<ContactForm?> GetById(int id)
        {
            return await _contactFormDal.Get(filter: form => form.id == id);
        }

        public ContactForm? GetByIdNoAsync(int id)
        {
            return _contactFormDal.GetByIdNoAsync(filter: form => form.id == id);
        }

        public int Delete(ContactForm contactForm)
        {
            int result = _contactFormDal.Delete(contactForm);
            return result == 1 ? 1 : 0;
        }
    }
}
