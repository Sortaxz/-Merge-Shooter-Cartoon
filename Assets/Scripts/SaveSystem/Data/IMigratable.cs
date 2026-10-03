namespace SaveSystem.Data
{
    public interface IMigratable
    {
        int Version { get; set; }
        int CurrentVersion { get; }
        
        /// <summary>
        /// Yükleme sonrasında otomatik olarak çağrılır. 
        /// Eski verileri yeni veri yapısına güncellemek için kullanılır.
        /// </summary>
        void Migrate();
    }
}
