using Xunit;

namespace BaseBallerApp.UITests;

[CollectionDefinition("01-Registration", DisableParallelization = true)]
public class Collection01_Registration { }

[CollectionDefinition("02-Login", DisableParallelization = true)]
public class Collection02_Login { }

[CollectionDefinition("03-AccountUpdate", DisableParallelization = true)]
public class Collection03_AccountUpdate { }

[CollectionDefinition("04-ProfileUpdate", DisableParallelization = true)]
public class Collection04_ProfileUpdate { }

[CollectionDefinition("05-PlayerProfile", DisableParallelization = true)]
public class Collection05_PlayerProfile { }

[CollectionDefinition("06-TeamProfile", DisableParallelization = true)]
public class Collection06_TeamProfile { }

[CollectionDefinition("07-TrainerProfile", DisableParallelization = true)]
public class Collection07_TrainerProfile { }

[CollectionDefinition("08-TeamFeatures", DisableParallelization = true)]
public class Collection08_TeamFeatures { }

[CollectionDefinition("09-Messaging", DisableParallelization = true)]
public class Collection09_Messaging { }

[CollectionDefinition("09z-AppScreenShots", DisableParallelization = true)]
public class Collection09z_AppScreenShots { }

[CollectionDefinition("09zz-Logout", DisableParallelization = true)]
public class Collection09zz_Logout { }

[CollectionDefinition("10-DeleteAccount", DisableParallelization = true)]
public class Collection10_DeleteAccount { }
