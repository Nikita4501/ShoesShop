namespace ShoesShop
{
    internal static class Core
    {
        private static ShoesShopEntities context;

        public static ShoesShopEntities Context
        {
            get
            {
                if (context == null)
                {
                    context = new ShoesShopEntities();
                }
                return context;
            }
        }

        public static void RefreshContext()
        {
            if (context != null)
            {
                context.Dispose();
            }
            context = new ShoesShopEntities();
        }
    }
}
