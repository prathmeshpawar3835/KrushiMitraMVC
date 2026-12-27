namespace KrushiMitra.Web.Services;

/// <summary>
/// Ready-made medicine names for the vet's dropdown. Names and type only: no dose or advice.
/// It cannot hold every brand on the market, so the vet can add any other name.
/// Drugs banned for animal use in India (diclofenac, aceclofenac, ketoprofen, nimesulide) are left out on purpose.
/// </summary>
public static class VetCatalog
{
    public static readonly (string Name, string Form)[] All =
        Of("Injection",
            "Oxytetracycline", "Oxytetracycline LA", "Enrofloxacin", "Ceftiofur", "Ceftriaxone", "Ceftriaxone + Tazobactam", "Cefquinome", "Cefoperazone", "Amoxicillin", "Amoxicillin + Cloxacillin", "Amoxicillin + Sulbactam",
            "Ampicillin + Cloxacillin", "Penicillin G", "Streptomycin + Penicillin", "Gentamicin", "Amikacin", "Tylosin", "Sulphadimidine", "Sulphadiazine + Trimethoprim", "Marbofloxacin", "Florfenicol",
            "Meloxicam", "Meloxicam + Paracetamol", "Flunixin", "Tolfenamic acid", "Analgin", "Paracetamol injection", "Dexamethasone", "Prednisolone", "Isoflupredone",
            "Chlorpheniramine", "Pheniramine maleate", "Ivermectin", "Doramectin", "Levamisole injection", "Closantel injection", "Buparvaquone", "Diminazene aceturate", "Imidocarb", "Quinapyramine", "Isometamidium",
            "Oxytocin", "Cloprostenol", "Dinoprost", "Buserelin", "Gonadorelin", "HCG", "Progesterone", "Estradiol", "Methylergometrine", "Valethamate bromide",
            "Vitamin A D3 E", "Vitamin B complex", "Vitamin C", "Vitamin K", "Vitamin E + Selenium", "Iron dextran", "Phosphorus (Sodium acid phosphate)", "Calcium Mg Phosphorus injection",
            "Atropine", "Xylazine", "Ketamine", "Lignocaine", "Adrenaline", "Frusemide", "Metoclopramide", "Pantoprazole", "Ranitidine", "Hyoscine", "Ethamsylate", "Tranexamic acid", "Tetanus toxoid", "Anti snake venom")
        .Concat(Of("Liquid",
            "Calcium borogluconate", "Calcium oral gel", "Propylene glycol", "Dextrose 25%", "Dextrose 5%", "Normal saline", "DNS", "Ringer lactate", "Liver tonic", "Uterine tonic", "Appetite tonic", "Calcium tonic",
            "Liquid paraffin", "Turpentine oil", "Anti-bloat liquid", "Povidone iodine", "Potassium permanganate", "Hydrogen peroxide", "Chlorhexidine", "Teat dip", "Deltamethrin", "Cypermethrin", "Amitraz", "Flumethrin pour-on",
            "Albendazole suspension", "Fenbendazole suspension", "Oxyclozanide + Levamisole", "Electrolyte liquid"))
        .Concat(Of("Bolus",
            "Albendazole", "Fenbendazole", "Oxfendazole", "Triclabendazole", "Oxyclozanide", "Closantel", "Levamisole", "Sulpha bolus", "Antidiarrhoeal bolus", "Ruminotoric bolus", "Appetite bolus",
            "Uterine cleansing bolus", "Furazolidone + Metronidazole", "Calcium bolus", "Meloxicam + Paracetamol bolus", "Nitrofurazone + Urea pessary", "Magnesium hydroxide bolus"))
        .Concat(Of("Tablet",
            "Paracetamol", "Meloxicam tablet", "Cefpodoxime", "Cephalexin", "Amoxicillin + Clavulanate", "Doxycycline", "Metronidazole", "Praziquantel", "Praziquantel + Pyrantel + Febantel", "Ivermectin tablet",
            "Ondansetron", "Famotidine", "Cetirizine", "Levocetirizine", "Multivitamin tablet", "Calcium tablet"))
        .Concat(Of("Powder",
            "Antacid", "Mineral mixture", "Chelated mineral mixture", "Calcium phosphorus powder", "Electrolyte powder", "Probiotic (yeast)", "Toxin binder", "Rumen buffer (sodium bicarbonate)", "Magnesium sulphate",
            "Bypass fat", "Ketosis powder", "Sulpha powder", "Anti-bloat powder", "Galactagogue (milk booster)", "Kaolin + Pectin"))
        .Concat(Of("Ointment",
            "Mastitis ointment", "Intramammary tube (lactating cow)", "Dry cow intramammary tube", "Udder cream", "Antiseptic ointment", "Povidone iodine ointment", "Silver sulphadiazine", "Gamma benzene + Proflavine cream",
            "Fly repellent spray", "Wound spray", "Eye ointment", "Eye / ear drops", "Zinc oxide paste"))
        .Concat(Of("Vaccine",
            "FMD vaccine", "HS vaccine", "BQ vaccine", "FMD + HS + BQ vaccine", "Brucella vaccine", "Theileria vaccine", "Lumpy skin (goat pox) vaccine", "Anthrax vaccine", "PPR vaccine", "Goat pox vaccine", "Sheep pox vaccine",
            "Enterotoxaemia vaccine", "Anti-rabies vaccine", "Canine DHPPi + L vaccine", "Ranikhet (Newcastle) vaccine", "IBD vaccine", "Fowl pox vaccine"))
        .ToArray();

    static IEnumerable<(string, string)> Of(string form, params string[] names) => names.Select(n => (n, form));
}
