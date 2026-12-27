# Writes Resources/SharedResource*.resx from the rows below. One row per text: key|en|mr|hi  (add new rows above the closing '@)
$ErrorActionPreference = 'Stop'
$dir = Join-Path $PSScriptRoot '..\src\KrushiMitra.Web\Resources'
$rows = @'
App.Name|KrushiMitra|कृषिमित्र|कृषिमित्र
App.Tagline|Smart Farming, Better Earnings|शेतीचा संपूर्ण हिशोब|खेती का पूरा हिसाब
Nav.Dashboard|Dashboard|डॅशबोर्ड|डैशबोर्ड
Nav.Farms|Farms & Plots|शेत व प्लॉट|खेत और प्लॉट
Nav.Crops|Crops|पिके|फसलें
Nav.Diary|Farm Diary|शेत डायरी|खेत डायरी
Nav.Spray|Spraying|फवारणी|छिड़काव
Nav.Fertilizer|Fertilizer|खत|उर्वरक
Nav.Irrigation|Irrigation|सिंचन|सिंचाई
Nav.Finance|Expenses & Income|खर्च व उत्पन्न|खर्च और आय
Nav.Labour|Labour|मजूर|मजदूर
Nav.Inventory|Inventory|साठा|स्टॉक
Nav.Harvest|Harvest|काढणी|कटाई
Nav.Sales|Sales|विक्री|बिक्री
Nav.Loans|Loans & Insurance|कर्ज व विमा|ऋण और बीमा
Nav.Reports|Reports|अहवाल|रिपोर्ट
Nav.Admin|Admin|प्रशासन|प्रशासन
Nav.Logout|Logout|बाहेर पडा|लॉग आउट
Nav.Login|Login|लॉगिन|लॉगिन
Nav.Register|Register|नोंदणी|पंजीकरण
Common.Add|Add|जोडा|जोड़ें
Common.Edit|Edit|बदला|बदलें
Common.Delete|Delete|काढून टाका|हटाएं
Common.Save|Save|जतन करा|सहेजें
Common.Cancel|Cancel|रद्द करा|रद्द करें
Common.Date|Date|तारीख|तारीख
Common.Name|Name|नाव|नाम
Common.Amount|Amount|रक्कम|राशि
Common.Notes|Notes|टिपण्णी|टिप्पणी
Common.Total|Total|एकूण|कुल
Common.Actions|Actions|कृती|कार्रवाई
Common.Search|Search|शोध|खोजें
Common.NoData|Nothing here yet. Add your first record.|अजून काहीही नाही. पहिली नोंद करा.|अभी कुछ नहीं. पहली प्रविष्टि जोड़ें.
Common.Saved|Saved successfully|यशस्वीरित्या जतन झाले|सफलतापूर्वक सहेजा गया
Common.Acres|acres|एकर|एकड़
Common.Language|Language|भाषा|भाषा
Common.Theme|Dark mode|गडद मोड|डार्क मोड
Common.Status|Status|स्थिती|स्थिति
Auth.Email|Email|ईमेल|ईमेल
Auth.Phone|Mobile number|मोबाईल नंबर|मोबाइल नंबर
Auth.Password|Password|पासवर्ड|पासवर्ड
Auth.FullName|Full name|पूर्ण नाव|पूरा नाम
Auth.Village|Village|गाव|गांव
Auth.Taluka|Taluka|तालुका|तहसील
Auth.District|District|जिल्हा|जिला
Auth.Consent|I agree to the Terms and Privacy Policy|मी अटी व गोपनीयता धोरणाशी सहमत आहे|मैं नियम और गोपनीयता नीति से सहमत हूं
Auth.RememberMe|Remember me|मला लक्षात ठेवा|मुझे याद रखें
Auth.InvalidLogin|Invalid email or password|ईमेल किंवा पासवर्ड चुकीचा आहे|ईमेल या पासवर्ड गलत है
Auth.LockedOut|Account locked. Try again later.|खाते तात्पुरते बंद. नंतर प्रयत्न करा.|खाता लॉक है. बाद में प्रयास करें.
Auth.Welcome|Welcome|स्वागत|स्वागत है
Dash.TotalFarms|Farms|शेते|खेत
Dash.TotalLand|Total land|एकूण जमीन|कुल जमीन
Dash.ActiveCrops|Active crops|चालू पिके|चालू फसलें
Dash.Expenses|Total expenses|एकूण खर्च|कुल खर्च
Dash.Income|Total income|एकूण उत्पन्न|कुल आय
Dash.Profit|Net profit / loss|निव्वळ नफा / तोटा|शुद्ध लाभ / हानि
Dash.PerAcre|Expense per acre|प्रति एकर खर्च|प्रति एकड़ खर्च
Dash.Pending|Pending payments|बाकी देणी|बकाया भुगतान
Dash.LowStock|Low stock items|कमी साठा|कम स्टॉक
Dash.ExpenseByCategory|Expenses by category|प्रकारानुसार खर्च|श्रेणी अनुसार खर्च
Dash.MonthlyTrend|Monthly expense vs income|मासिक खर्च व उत्पन्न|मासिक खर्च और आय
Dash.QuickActions|Quick actions|जलद नोंदी|त्वरित कार्य
Dash.Disclaimer|Weather and market prices need a configured live provider. No fake data is shown.|हवामान व बाजारभाव यासाठी थेट सेवा जोडणे आवश्यक आहे. खोटी माहिती दाखवली जात नाही.|मौसम और बाजार भाव के लिए लाइव सेवा जोड़ना आवश्यक है. नकली डेटा नहीं दिखाया जाता.
Farm.SurveyNo|Survey / Gat number|सर्व्हे / गट क्रमांक|सर्वे / गट नंबर
Farm.Area|Area (acres)|क्षेत्र (एकर)|क्षेत्र (एकड़)
Farm.Soil|Soil type|जमिनीचा प्रकार|मिट्टी का प्रकार
Farm.Irrigation|Irrigation source|पाण्याचा स्रोत|सिंचाई स्रोत
Farm.Budget|Annual budget|वार्षिक अंदाजपत्रक|वार्षिक बजट
Farm.Plots|Plots|प्लॉट|प्लॉट
Farm.AddPlot|Add plot|प्लॉट जोडा|प्लॉट जोड़ें
Crop.Variety|Variety|वाण|किस्म
Crop.Stage|Growth stage|वाढीची अवस्था|विकास अवस्था
Crop.Sowing|Sowing / planting date|पेरणी / लागवड तारीख|बुवाई / रोपण तारीख
Crop.Harvest|Expected harvest|अपेक्षित काढणी|अपेक्षित कटाई
Crop.Plot|Plot|प्लॉट|प्लॉट
Crop.Crop|Crop|पीक|फसल
Spray.Pest|Disease / pest|रोग / कीड|रोग / कीट
Spray.Reason|Reason|कारण|कारण
Spray.Water|Water (litres)|पाणी (लिटर)|पानी (लीटर)
Spray.Labour|Labour cost|मजुरी खर्च|मजदूरी खर्च
Spray.Equipment|Equipment cost|यंत्र खर्च|उपकरण खर्च
Spray.Transport|Transport cost|वाहतूक खर्च|परिवहन खर्च
Spray.Product|Product|औषध|दवा
Spray.Quantity|Quantity used|वापरलेले प्रमाण|उपयोग की मात्रा
Spray.Total|Total spray cost|एकूण फवारणी खर्च|कुल छिड़काव खर्च
Spray.PerAcre|Cost per acre|प्रति एकर खर्च|प्रति एकड़ खर्च
Spray.Next|Next spray date|पुढील फवारणी तारीख|अगला छिड़काव
Spray.Safety|Always follow the product label for dosage, pre-harvest interval and safety. KrushiMitra does not prescribe pesticides.|मात्रा, काढणीपूर्व कालावधी व सुरक्षेसाठी औषधाच्या लेबलचे पालन करा. कृषिमित्र औषधे सुचवत नाही.|मात्रा, कटाई पूर्व अवधि और सुरक्षा के लिए लेबल का पालन करें. कृषिमित्र दवा नहीं सुझाता.
Spray.StockShort|Not enough stock for the selected product.|निवडलेल्या औषधाचा साठा अपुरा आहे.|चुने गए उत्पाद का स्टॉक कम है.
Inv.Item|Item|वस्तू|वस्तु
Inv.Category|Category|प्रकार|श्रेणी
Inv.Unit|Unit|एकक|इकाई
Inv.Stock|In stock|साठा|स्टॉक में
Inv.MinStock|Minimum stock|किमान साठा|न्यूनतम स्टॉक
Inv.UnitCost|Unit cost|एकक किंमत|इकाई लागत
Inv.Purchase|Purchase / stock in|खरेदी / साठा वाढवा|खरीद / स्टॉक जोड़ें
Inv.Quantity|Quantity|प्रमाण|मात्रा
Inv.Expiry|Expiry date|मुदत संपण्याची तारीख|समाप्ति तिथि
Inv.Batch|Batch number|बॅच क्रमांक|बैच नंबर
Fin.Category|Category|प्रकार|श्रेणी
Fin.Paid|Paid|दिलेले|चुकाया
Fin.Outstanding|Outstanding|बाकी|बकाया
Fin.Mode|Payment mode|पेमेंट पद्धत|भुगतान का तरीका
Fin.Expense|Expense|खर्च|खर्च
Fin.Income|Income|उत्पन्न|आय
Fin.Description|Description|तपशील|विवरण
Rep.ProfitLoss|Profit & loss|नफा-तोटा|लाभ-हानि
Rep.CostPerKg|Cost per kg|प्रति किलो खर्च|प्रति किलो लागत
Rep.CostPerQuintal|Cost per quintal|प्रति क्विंटल खर्च|प्रति क्विंटल लागत
Rep.BreakEven|Break-even price per kg|समतोल भाव प्रति किलो|ब्रेक-ईवन भाव प्रति किलो
Rep.Roi|Return on investment|गुंतवणुकीवरील परतावा|निवेश पर प्रतिफल
Rep.ProfitPerAcre|Profit per acre|प्रति एकर नफा|प्रति एकड़ लाभ
Rep.Margin|Profit margin|नफा टक्केवारी|लाभ प्रतिशत
Rep.ExportCsv|Export CSV|सीएसव्ही डाउनलोड|सीएसवी डाउनलोड
Harvest.Quantity|Harvested (kg)|काढणी (किलो)|कटाई (किलो)
Harvest.Damaged|Damaged (kg)|खराब माल (किलो)|खराब माल (किलो)
Harvest.Wastage|Wastage (kg)|नासाडी (किलो)|बर्बादी (किलो)
Harvest.Net|Net saleable (kg)|विक्रीयोग्य (किलो)|बिक्री योग्य (किलो)
Harvest.Grade|Grade|प्रत|ग्रेड
Sale.Buyer|Buyer|खरेदीदार|खरीदार
Sale.Channel|Sale channel|विक्री पद्धत|बिक्री माध्यम
Sale.Rate|Rate per kg|दर प्रति किलो|दर प्रति किलो
Sale.Commission|Commission|आडत / कमिशन|आढ़त / कमीशन
Sale.Net|Net amount|निव्वळ रक्कम|शुद्ध राशि
Sale.Invoice|Invoice|बिल|बिल
Err.Forbidden|You do not have permission to do this.|हे करण्याची तुम्हाला परवानगी नाही.|आपको यह करने की अनुमति नहीं है.
Err.NotFound|Not found|सापडले नाही|नहीं मिला
Err.Generic|Something went wrong. Please try again.|काहीतरी चुकले. पुन्हा प्रयत्न करा.|कुछ गलत हो गया. पुनः प्रयास करें.
Val.Required|This field is required|हे आवश्यक आहे|यह आवश्यक है
Val.Positive|Enter a value greater than zero|शून्यापेक्षा जास्त किंमत टाका|शून्य से अधिक मान दर्ज करें
Common.Pay|Pay|द्या|चुकाएं
Common.Type|Type|प्रकार|प्रकार
Common.Cost|Cost|खर्च|लागत
Common.Copy|Duplicate|प्रत करा|प्रतिलिपि
Labour.Worker|Worker|मजूर|मजदूर
Labour.AddWorker|Add worker|मजूर जोडा|मजदूर जोड़ें
Labour.Attendance|Attendance|हजेरी|उपस्थिति
Labour.Rate|Wage rate|मजुरी दर|मजदूरी दर
Labour.WageType|Wage type|मजुरी प्रकार|मजदूरी प्रकार
Labour.Earned|Earned|कमावलेले|अर्जित
Labour.Pending|Pending wages|बाकी मजुरी|बकाया मजदूरी
Labour.Units|Days / hours / pieces|दिवस / तास / नग|दिन / घंटे / नग
Labour.Overtime|Overtime hours|जादा तास|ओवरटाइम घंटे
Irr.Method|Method|पद्धत|तरीका
Irr.Source|Water source|पाण्याचा स्रोत|जल स्रोत
Irr.Duration|Duration (hours)|कालावधी (तास)|अवधि (घंटे)
Irr.Electricity|Electricity (units)|वीज (युनिट)|बिजली (यूनिट)
Irr.Diesel|Diesel (litres)|डिझेल (लिटर)|डीजल (लीटर)
Fert.Kind|Fertilizer type|खताचा प्रकार|उर्वरक प्रकार
Loan.Lender|Lender|कर्ज देणारा|ऋणदाता
Loan.Principal|Principal|मुद्दल|मूलधन
Loan.Rate|Interest % per year|व्याज % वार्षिक|ब्याज % वार्षिक
Loan.Tenure|Tenure (months)|मुदत (महिने)|अवधि (महीने)
Loan.Emi|EMI|हप्ता (ईएमआय)|किस्त (ईएमआय)
Loan.Outstanding|Outstanding principal|बाकी मुद्दल|बकाया मूलधन
Loan.Schedule|Repayment schedule|परतफेड वेळापत्रक|चुकौती अनुसूची
Loan.PayNext|Pay next installment|पुढील हप्ता भरा|अगली किस्त भरें
Loan.Interest|Interest|व्याज|ब्याज
Ins.Policy|Insurance policies|विमा पॉलिसी|बीमा पॉलिसी
Ins.Number|Policy number|पॉलिसी क्रमांक|पॉलिसी नंबर
Ins.Insurer|Insurer|विमा कंपनी|बीमा कंपनी
Ins.Premium|Premium|हप्ता|प्रीमियम
Ins.Sum|Sum insured|विमा रक्कम|बीमित राशि
Ins.Ends|Valid till|मुदत संपते|वैधता
Nav.Soil|Soil tests|माती परीक्षण|मिट्टी जांच
Nav.Water|Water tests|पाणी परीक्षण|पानी जांच
Nav.Animals|Animals|जनावरे|पशु
Nav.Milk|Milk records|दूध नोंद|दूध रिकॉर्ड
Nav.Vet|Vaccination & vet|लसीकरण व पशुवैद्य|टीकाकरण व पशुचिकित्सा
Nav.Schemes|Govt schemes|सरकारी योजना|सरकारी योजनाएं
Nav.Support|Support & feedback|मदत व अभिप्राय|सहायता व प्रतिक्रिया
Nav.Marketplace|Produce market|शेतमाल बाजार|उपज बाजार
Nav.Shops|Agri shops & prices|कृषी दुकाने व भाव|कृषि दुकानें व भाव
Nav.Equipment|Equipment booking|यंत्र भाडे|उपकरण बुकिंग
Nav.Experts|Experts|तज्ञ सल्ला|विशेषज्ञ सलाह
Nav.Community|Community|शेतकरी समुदाय|किसान समुदाय
Nav.Assistant|AI assistant|एआय सहाय्यक|एआई सहायक
Nav.Weather|Weather|हवामान|मौसम
Nav.Market|Market prices|बाजारभाव|बाजार भाव
Nav.Notifications|Notifications|सूचना|सूचनाएं
Nav.Documents|Documents|कागदपत्रे|दस्तावेज़
Nav.Subscription|Subscription|सदस्यत्व|सदस्यता
Nav.Help|Help|मदत|सहायता
Nav.Privacy|My data|माझी माहिती|मेरा डेटा
Nav.GroupFarm|Farm|शेती|खेती
Nav.GroupMoney|Money|पैसे|पैसा
Nav.GroupMarket|Market|बाजार|बाजार
Nav.GroupLearn|Info & help|माहिती|जानकारी
Val.TooLong|Too long|खूप मोठे|बहुत लंबा
Val.Range|Value out of range|किंमत मर्यादेबाहेर|मान सीमा से बाहर
Val.Invalid|Invalid value|चुकीची किंमत|अमान्य मान
Scheme.Disclaimer|Scheme details are entered by administrators from official sources. Always confirm eligibility and deadlines on the official website.|योजनेची माहिती अधिकृत स्रोतांवरून प्रशासक भरतात. पात्रता व मुदत अधिकृत संकेतस्थळावर तपासा.|योजना की जानकारी अधिकृत स्रोतों से प्रशासक भरते हैं. पात्रता और समय सीमा आधिकारिक वेबसाइट पर जांचें.
Plan.Upgrade|This feature is not included in your plan.|हे वैशिष्ट्य तुमच्या प्लॅनमध्ये नाही.|यह सुविधा आपके प्लान में शामिल नहीं है.
F.Date|Date|तारीख|तारीख
F.Notes|Notes|टिपण्णी|टिप्पणी
F.Name|Name|नाव|नाम
F.Ph|pH|pH|pH
F.Ec|EC|EC|EC
F.Litres|Litres|लिटर|लीटर
F.Cost|Cost ₹|खर्च ₹|लागत ₹
F.Subject|Subject|विषय|विषय
F.Message|Message|संदेश|संदेश
F.Kind|Type|प्रकार|प्रकार
F.TagNo|Tag / ID|कान क्रमांक|टैग नंबर
F.Species|Species|जात|प्रजाति
F.Laboratory|Laboratory|प्रयोगशाळा|प्रयोगशाला
F.AnimalId|Animal|जनावर|पशु
F.Deadline|Deadline|अंतिम तारीख|अंतिम तिथि
F.OfficialUrl|Official website|अधिकृत संकेतस्थळ|आधिकारिक वेबसाइट
F.LastUpdated|Last updated|अद्यतनित|अपडेट
Common.Back|Back|मागे|वापस
Common.Yes|Yes|होय|हां
Common.No|No|नाही|नहीं
Common.Submit|Submit|पाठवा|भेजें
Common.Close|Close|बंद करा|बंद करें
Common.Print|Print|प्रिंट|प्रिंट
Common.Unavailable|Not available — live provider not configured|उपलब्ध नाही — थेट सेवा जोडलेली नाही|उपलब्ध नहीं — लाइव सेवा कॉन्फ़िगर नहीं है
Auth.AccountType|I am a|मी आहे|मैं हूँ
Auth.BusinessName|Business name (not needed for farmers)|व्यवसायाचे नाव (शेतकऱ्यांना गरज नाही)|व्यवसाय का नाम (किसानों के लिए आवश्यक नहीं)
Acc.Farmer|Farmer|शेतकरी|किसान
Acc.Shop|Agri shop owner|कृषी दुकानदार|कृषि दुकानदार
Acc.Trader|Trader / buyer|व्यापारी / खरेदीदार|व्यापारी / खरीदार
Acc.Expert|Agriculture expert|कृषी तज्ञ|कृषि विशेषज्ञ
Acc.Equipment|Equipment / tractor service|यंत्र / ट्रॅक्टर सेवा|उपकरण / ट्रैक्टर सेवा
Nav.Khata|Credit book|उधारी वही|उधार खाता
Od.Title|Old udhari|जुनी उधारी|पुरानी उधारी
Od.FromExcel|Upload from Excel|Excel मधून भरा|Excel से भरें
Od.ByHand|Add one by hand|हाताने एकेक भरा|हाथ से एक-एक भरें
Od.Help|Download the sample, fill name and amount (mobile, village and lane are optional), and upload it. You will first see a check list.|नमुना फाईल डाउनलोड करा, नाव आणि रक्कम भरा (मोबाईल, गाव, वस्ती ऐच्छिक) आणि upload करा. आधी तपासणी यादी दिसेल.|नमूना फ़ाइल डाउनलोड करें, नाम और रकम भरें (मोबाइल, गाँव, बस्ती वैकल्पिक) और अपलोड करें. पहले जाँच सूची दिखेगी.
Od.Sample|Download sample|नमुना डाउनलोड करा|नमूना डाउनलोड करें
Od.File|Excel or CSV file|Excel किंवा CSV फाईल|Excel या CSV फ़ाइल
Od.AsOn|Udhari as on|या तारखेची उधारी|इस तारीख की उधारी
Od.Check|Check the list|यादी तपासा|सूची जाँचें
Od.Amount|Amount to receive|येणे रक्कम|लेनी रकम
Od.Detail|Lane / area / other mark|वस्ती / गल्ली / इतर ओळख|बस्ती / गली / अन्य पहचान
Od.Note|Old udhari|मागील उधारी|पिछली उधारी
Od.Clear|Ready to add|जोडायला तयार|जोड़ने के लिए तैयार
Od.Waiting|Set aside|बाजूला काढलेली नावे|अलग रखे गए नाम
Od.WaitingHelp|These are not added until you decide. For another person with the same name, fill the lane or other mark.|तुम्ही ठरवेपर्यंत ही नावे जोडली जाणार नाहीत. त्याच नावाचा वेगळा माणूस असेल तर वस्ती किंवा इतर ओळख भरा.|आपके तय करने तक ये नाम नहीं जुड़ेंगे. उसी नाम का दूसरा व्यक्ति हो तो बस्ती या अन्य पहचान भरें.
Od.Clash|This name is there more than once|हे नाव एकापेक्षा जास्त वेळा आहे|यह नाम एक से अधिक बार है
Od.InBook|Already in udhari vahi|उधारी वहीत आधीच|उधार बही में पहले से
Od.What|What to do|काय करायचं|क्या करें
Od.Later|Decide later|नंतर ठरवतो|बाद में तय करें
Od.Other|Another person (fill the mark)|वेगळा माणूस (ओळख भरा)|दूसरा व्यक्ति (पहचान भरें)
Od.Same|Same person, add to|तोच माणूस, यात जोडा|वही व्यक्ति, इसमें जोड़ें
Od.Skip|Do not add|जोडू नका|न जोड़ें
Od.Download|Download set-aside names|बाजूला काढलेली यादी डाउनलोड करा|अलग रखी सूची डाउनलोड करें
Od.NewFile|Another file|दुसरी फाईल|दूसरी फ़ाइल
Od.Added|{0} added|{0} जणांची उधारी जोडली|{0} लोगों की उधारी जोड़ी गई
Od.BadFile|Choose an .xlsx or UTF-8 .csv file up to 1 MB.|1 MB पर्यंतची .xlsx किंवा CSV UTF-8 फाईल निवडा.|1 MB तक की .xlsx या CSV UTF-8 फ़ाइल चुनें.
Od.Empty|There are no rows to add.|फाईलमध्ये जोडण्यासारखी ओळ नाही.|फ़ाइल में जोड़ने लायक पंक्ति नहीं है.
Od.TooMany|At most 1000 rows at a time.|एका वेळी जास्तीत जास्त 1000 ओळी.|एक बार में अधिकतम 1000 पंक्तियाँ.
Od.BadName|Check the name|नाव तपासा|नाम जाँचें
Od.BadPhone|Check the mobile number|मोबाईल नंबर तपासा|मोबाइल नंबर जाँचें
Vd.Registered.NoAdd|This doctor is registered in the app. Bills and payments are written only by the doctor.|हे डॉक्टर अ‍ॅपवर नोंदणीकृत आहेत. बिल आणि पैशांची नोंद फक्त डॉक्टरच करतात.|यह डॉक्टर ऐप पर पंजीकृत हैं. बिल और भुगतान की प्रविष्टि केवल डॉक्टर करते हैं.
Vd.DoctorRecords|Only the doctor writes bills and money received here. You can see them and get a notification each time.|इथे बिल आणि मिळालेले पैसे फक्त डॉक्टर नोंदवतात. तुम्ही ते पाहू शकता आणि प्रत्येक वेळी सूचना येईल.|यहाँ बिल और मिले पैसे केवल डॉक्टर दर्ज करते हैं. आप देख सकते हैं और हर बार सूचना मिलेगी.
Vn.Added|The doctor added an amount to your account|डॉक्टरांनी तुमच्या खात्यात रक्कम लिहिली|डॉक्टर ने आपके खाते में रकम लिखी
Vn.Received|The doctor recorded your payment|डॉक्टरांनी तुमचे पैसे मिळाल्याची नोंद केली|डॉक्टर ने आपका भुगतान दर्ज किया
Vn.Removed|The doctor removed an entry from your account|डॉक्टरांनी तुमच्या खात्यातील नोंद काढली|डॉक्टर ने आपके खाते की प्रविष्टि हटाई
Vn.Opening|The doctor added your old udhari|डॉक्टरांनी तुमची मागील उधारी नोंदवली|डॉक्टर ने आपकी पिछली उधारी दर्ज की
Vn.BillRemoved|The doctor cancelled a bill|डॉक्टरांनी बिल रद्द केले|डॉक्टर ने बिल रद्द किया
Khata.ToReceive|To receive|येणे बाकी|लेना बाकी
Khata.ToPay|To pay|देणे बाकी|देना बाकी
Khata.Settled|Settled|हिशोब पूर्ण|हिसाब पूरा
Khata.Speak|Say or type an entry|बोलून किंवा टाईप करून नोंद करा|बोलकर या टाइप करके दर्ज करें
Khata.SpeakHint|e.g. Ramesh 500 udhar|उदा. रमेशला पाचशे रुपये उधार दिले|जैसे रमेश को 500 रुपये उधार दिए
Khata.Mic|Speak|बोला|बोलें
Khata.Understand|Understand|समजून घ्या|समझें
Khata.NewParty|New person|नवीन पार्टी|नई पार्टी
Khata.Kind|Type|प्रकार|प्रकार
Khata.KindCustomer|Customer|ग्राहक|ग्राहक
Khata.KindSupplier|Supplier|पुरवठादार|आपूर्तिकर्ता
Khata.KindWorker|Worker|मजूर|मजदूर
Khata.KindOther|Other|इतर|अन्य
Khata.Search|Search name or phone|नाव किंवा फोन शोधा|नाम या फोन खोजें
Khata.Amount|Amount|रक्कम|राशि
Khata.Date|Date|तारीख|तारीख
Khata.Due|Promised date|परतफेडीची तारीख|भुगतान की तारीख
Khata.Gave|I gave|मी दिले|मैंने दिए
Khata.Got|I got|मला मिळाले|मुझे मिले
Khata.Balance|Balance|बाकी|बकाया
Khata.Direction|Given or received|दिले की मिळाले|दिए या मिले
Khata.Print|Print / PDF|प्रिंट / पीडीएफ|प्रिंट / पीडीएफ
Khata.Delete|Delete entry|नोंद काढा|प्रविष्टि हटाएं
Khata.DeleteParty|Delete person|पार्टी काढा|पार्टी हटाएं
Khata.Confirm|Check and save|तपासा आणि जतन करा|जांचें और सहेजें
Khata.NeedParty|Add a person first.|आधी पार्टी जोडा.|पहले पार्टी जोड़ें.
Khata.ReminderText|Hello {0}, a balance of Rs {1} is pending. Please pay when possible.|नमस्कार {0}, आपली ₹{1} बाकी आहे. कृपया सोयीनुसार द्यावी.|नमस्ते {0}, आपके ₹{1} बकाया हैं. कृपया सुविधा से भुगतान करें.
Khata.ReminderNote|Opens your own app with the message ready; you press send.|तुमच्या ॲपमध्ये संदेश तयार उघडतो; पाठवायचे तुम्हीच.|आपके ऐप में संदेश तैयार खुलता है; भेजना आपको है.
Khata.BadParty|Enter a name and a valid phone number.|नाव आणि योग्य फोन नंबर भरा.|नाम और सही फोन नंबर भरें.
Khata.BadAmount|Enter a valid amount.|योग्य रक्कम भरा.|सही राशि भरें.
Khata.NotSettled|Settle the balance before deleting.|काढण्यापूर्वी बाकी पूर्ण करा.|हटाने से पहले बकाया पूरा करें.
Adm.Farmers|Farmers|शेतकरी|किसान
Adm.NewFarmers|New in 30 days|३० दिवसांत नवीन|30 दिन में नए
Adm.Users|Users|युजर|उपयोगकर्ता
Adm.OpenTickets|Open tickets|उघड्या तक्रारी|खुली शिकायतें
Adm.Roles|Roles and permissions|भूमिका व परवानग्या|भूमिकाएँ और अनुमतियाँ
Adm.Plans|Subscription plans|सदस्यत्व प्लॅन|सदस्यता प्लान
Adm.Coupons|Coupons|कूपन|कूपन
Adm.Moderation|Moderation|तपासणी|निगरानी
Adm.Tickets|Support tickets|मदत तक्रारी|सहायता शिकायतें
Adm.Audit|Audit log|ऑडिट नोंद|ऑडिट लॉग
Adm.Settings|Integrations|जोडण्या|इंटीग्रेशन
Current plan:|Current plan:|सध्याचा प्लॅन:|मौजूदा प्लान:
valid till|valid till|वैधता|वैधता
days|days|दिवस|दिन
farm(s)|farm(s)|शेत|खेत
plot(s)|plot(s)|प्लॉट|प्लॉट
user(s)|user(s)|युजर|उपयोगकर्ता
AI requests / month|AI requests / month|एआय प्रश्न / महिना|एआई प्रश्न / महीना
MB documents|MB documents|एमबी कागदपत्रे|एमबी दस्तावेज़
Advanced reports|Advanced reports|सविस्तर अहवाल|विस्तृत रिपोर्ट
Voice entry|Voice entry|आवाजाने नोंद|आवाज़ से प्रविष्टि
Weather advice|Weather advice|हवामान सल्ला|मौसम सलाह
Market prices|Market prices|बाजारभाव|मंडी भाव
Livestock|Livestock|पशुधन|पशुधन
Buy / renew|Buy / renew|खरेदी / नूतनीकरण|खरीदें / नवीनीकरण
Coupon code|Coupon code|कूपन कोड|कूपन कोड
Payments|Payments|पेमेंट|भुगतान
Online payments are not configured on this server. Paid plans cannot be purchased until the administrator adds Razorpay keys.|Online payments are not configured on this server. Paid plans cannot be purchased until the administrator adds Razorpay keys.|ऑनलाइन पेमेंट अजून सुरू केलेलं नाही, त्यामुळे सशुल्क प्लॅन सध्या घेता येत नाही.|ऑनलाइन भुगतान अभी शुरू नहीं है, इसलिए सशुल्क प्लान अभी नहीं लिया जा सकता.
Free|Free|मोफत|मुफ़्त
Premium|Premium|प्रीमियम|प्रीमियम
Professional|Professional|प्रोफेशनल|प्रोफेशनल
Dry conditions expected.|Dry conditions expected.|कोरडं हवामान अपेक्षित.|सूखा मौसम रहने का अनुमान.
Little rain expected — follow your normal schedule.|Little rain expected — follow your normal schedule.|पाऊस कमी अपेक्षित, नेहमीचं वेळापत्रक ठेवा.|बारिश कम होने का अनुमान, सामान्य कार्यक्रम रखें.
No major rain or wind forecast in the next 48 hours (forecast only).|No major rain or wind forecast in the next 48 hours (forecast only).|पुढील ४८ तासांत मोठा पाऊस किंवा वारा अपेक्षित नाही (फक्त अंदाज).|अगले 48 घंटों में तेज़ बारिश या हवा का अनुमान नहीं (केवल अनुमान).
Rain likely in the next 48 hours — spray may wash off.|Rain likely in the next 48 hours — spray may wash off.|पुढील ४८ तासांत पावसाची शक्यता, फवारणी धुऊन जाऊ शकते.|अगले 48 घंटों में बारिश संभव, छिड़काव धुल सकता है.
Strong wind forecast — spray drift risk.|Strong wind forecast — spray drift risk.|जोरदार वाऱ्याचा अंदाज, औषध उडून जाऊ शकतं.|तेज़ हवा का अनुमान, दवा उड़ सकती है.
Rain possible — plan harvest/drying and packaging accordingly.|Rain possible — plan harvest/drying and packaging accordingly.|पाऊस येऊ शकतो, काढणी, वाळवणी आणि पॅकिंगचं नियोजन करा.|बारिश हो सकती है, कटाई, सुखाने और पैकिंग की योजना बनाएँ.
Very high temperature forecast — protect crops/workers; irrigate in the evening.|Very high temperature forecast — protect crops/workers; irrigate in the evening.|खूप उष्णतेचा अंदाज, पिकं व मजूर जपा, संध्याकाळी पाणी द्या.|बहुत गर्मी का अनुमान, फसल व मज़दूर बचाएँ, शाम को सिंचाई करें.
Very heavy rain forecast within 7 days — check drainage and stored produce.|Very heavy rain forecast within 7 days — check drainage and stored produce.|७ दिवसांत अतिवृष्टीचा अंदाज, पाण्याचा निचरा व साठवलेला माल तपासा.|7 दिन में भारी बारिश का अनुमान, जल निकासी व भंडारित उपज जाँचें.
Rain forecast, consider postponing irrigation.|Rain forecast, consider postponing irrigation.|पावसाचा अंदाज आहे, पाणी देणं पुढे ढकला.|बारिश का अनुमान है, सिंचाई टालें.
Spray|Spray|फवारणी|छिड़काव
Irrigation|Irrigation|सिंचन|सिंचाई
Harvest|Harvest|काढणी|कटाई
Heat|Heat|उष्णता|गर्मी
Heavy rain|Heavy rain|अतिवृष्टी|भारी बारिश
Forecast for|Forecast for|अंदाज:|अनुमान:
source Open-Meteo|source Open-Meteo|स्रोत ओपन-मेटिओ|स्रोत ओपन-मेटिओ
a forecast, not a guarantee.|a forecast, not a guarantee.|हा अंदाज आहे, खात्री नाही.|यह अनुमान है, गारंटी नहीं.
Date|Date|तारीख|तारीख
Max °C|Max °C|कमाल °C|अधिकतम °C
Min °C|Min °C|किमान °C|न्यूनतम °C
Rain mm|Rain mm|पाऊस मिमी|बारिश मिमी
Rain %|Rain %|पाऊस %|बारिश %
Wind km/h|Wind km/h|वारा किमी/तास|हवा किमी/घं
Weather is temporarily unavailable. We never show made-up weather — please try again later.|Weather is temporarily unavailable. We never show made-up weather — please try again later.|हवामान माहिती सध्या मिळत नाही. थोड्या वेळाने पुन्हा पाहा.|मौसम जानकारी अभी उपलब्ध नहीं. थोड़ी देर बाद देखें.
SMS composer|SMS composer|एसएमएस लिहा|एसएमएस लिखें
Mark all read|Mark all read|सर्व वाचले|सब पढ़ा हुआ
Recent|Recent|अलीकडचे|हाल के
Message|Message|संदेश|संदेश
To (phone)|To (phone)|फोन नंबर|फोन नंबर
Prepare SMS|Prepare SMS|एसएमएस तयार करा|एसएमएस तैयार करें
Open SMS app|Open SMS app|एसएमएस ॲप उघडा|एसएमएस ऐप खोलें
I sent it|I sent it|मी पाठवला|मैंने भेज दिया
I consent to use the SMS composer for farm-related messages (you can withdraw anytime)|I consent to use the SMS composer for farm-related messages (you can withdraw anytime)|शेतीविषयक संदेशांसाठी एसएमएस सुविधा वापरायला माझी संमती आहे (कधीही मागे घेता येते)|खेती से जुड़े संदेशों के लिए एसएमएस सुविधा की मेरी सहमति है (कभी भी वापस ले सकते हैं)
Export|Export|डाउनलोड|डाउनलोड
Privacy and data|Privacy and data|गोपनीयता व डेटा|गोपनीयता और डेटा
Export my data|Export my data|माझा डेटा डाउनलोड करा|मेरा डेटा डाउनलोड करें
Download farms, finance, diary and inventory of your account as JSON.|Download farms, finance, diary and inventory of your account as JSON.|तुमच्या खात्यातील शेत, हिशोब, डायरी आणि साठा जेएसओएन फाईलमध्ये मिळेल.|आपके खाते के खेत, हिसाब, डायरी और स्टॉक जेएसओएन फ़ाइल में मिलेंगे.
Delete my account|Delete my account|माझं खातं काढा|मेरा खाता हटाएँ
Your profile is anonymised and sign-in is disabled. This cannot be undone.|Your profile is anonymised and sign-in is disabled. This cannot be undone.|तुमची ओळख काढली जाईल आणि लॉगिन बंद होईल. हे परत करता येत नाही.|आपकी पहचान हटा दी जाएगी और लॉगिन बंद होगा. इसे वापस नहीं किया जा सकता.
Current password|Current password|सध्याचा पासवर्ड|मौजूदा पासवर्ड
Delete account|Delete account|खातं काढा|खाता हटाएँ
Speak|Speak|बोला|बोलें
Voice / quick entry|Voice / quick entry|बोलून नोंद|बोलकर प्रविष्टि
Speak or type (Marathi / Hindi / English)|Speak or type (Marathi / Hindi / English)|बोला किंवा टाईप करा|बोलें या टाइप करें
Understand|Understand|समजून घ्या|समझें
Speech recognition uses your browser's built-in feature (Chrome/Edge); text is parsed on our server by fixed rules. Nothing is saved until you confirm below.|Speech recognition uses your browser's built-in feature (Chrome/Edge); text is parsed on our server by fixed rules. Nothing is saved until you confirm below.|आवाज ओळख तुमच्या ब्राउझरची आहे. तुम्ही खात्री केल्याशिवाय काहीही जतन होत नाही.|आवाज़ पहचान आपके ब्राउज़र की है. आपकी पुष्टि के बिना कुछ सहेजा नहीं जाता.
Confirm and save|Confirm and save|तपासून जतन करा|जाँचकर सहेजें
Activity|Activity|काम|काम
Crop|Crop|पीक|फसल
Cost ₹|Cost ₹|खर्च ₹|खर्च ₹
Notes|Notes|टिपणी|टिप्पणी
Crop doctor|Crop doctor|पीक डॉक्टर|फसल डॉक्टर
Answers about your own spending and stock come from your records. Other answers are AI suggestions, not expert advice — never use them for pesticide doses or mixtures.|Answers about your own spending and stock come from your records. Other answers are AI suggestions, not expert advice — never use them for pesticide doses or mixtures.|तुमच्या खर्च व साठ्याची उत्तरे तुमच्या नोंदींवरून येतात. इतर उत्तरे एआय ची सूचना आहे, तज्ञांचा सल्ला नाही. औषधाच्या मात्रेसाठी वापरू नका.|आपके खर्च व स्टॉक के उत्तर आपके रिकॉर्ड से आते हैं. बाकी उत्तर एआई के सुझाव हैं, विशेषज्ञ सलाह नहीं. दवा की मात्रा के लिए उपयोग न करें.
Ask a question|Ask a question|प्रश्न विचारा|सवाल पूछें
Ask|Ask|विचारा|पूछें
AI use this month:|AI use this month:|या महिन्यातील एआय वापर:|इस महीने एआई उपयोग:
History|History|आधीचे प्रश्न|पिछले सवाल
Delete all|Delete all|सर्व काढा|सब हटाएँ
Photo (JPEG / PNG / WebP, up to 5 MB)|Photo (JPEG / PNG / WebP, up to 5 MB)|फोटो (५ एमबी पर्यंत)|फोटो (5 एमबी तक)
What do you see? (optional)|What do you see? (optional)|तुम्हाला काय दिसतंय? (ऐच्छिक)|आपको क्या दिख रहा है? (वैकल्पिक)
Analyse|Analyse|तपासा|जाँचें
Photo-based suggestions are|Photo-based suggestions are|फोटोवरून दिलेल्या सूचना|फोटो के आधार पर सुझाव
unverified|unverified|खात्री न केलेल्या|असत्यापित
and can be wrong. They are not a diagnosis. No pesticide names, doses or mixtures are given — consult a local agriculture expert before any chemical use.|and can be wrong. They are not a diagnosis. No pesticide names, doses or mixtures are given — consult a local agriculture expert before any chemical use.|असतात आणि चुकू शकतात. हे निदान नाही. रसायन वापरण्याआधी स्थानिक कृषी तज्ञाचा सल्ला घ्या.|होते हैं और गलत हो सकते हैं. यह निदान नहीं है. रसायन से पहले स्थानीय कृषि विशेषज्ञ से पूछें.
Upload|Upload|अपलोड करा|अपलोड करें
Note|Note|टीप|नोट
PDF / JPG / PNG / WebP up to 5 MB. Files are checked by content, stored privately for your account only, and not malware-scanned (no scanner is integrated) — do not open files you did not upload.|PDF / JPG / PNG / WebP up to 5 MB. Files are checked by content, stored privately for your account only, and not malware-scanned (no scanner is integrated) — do not open files you did not upload.|५ एमबी पर्यंत पीडीएफ किंवा फोटो. फाईल्स फक्त तुमच्या खात्यासाठी साठवल्या जातात. त्यांची व्हायरस तपासणी होत नाही.|5 एमबी तक पीडीएफ या फोटो. फ़ाइलें केवल आपके खाते के लिए रखी जाती हैं. इनकी वायरस जाँच नहीं होती.
Commodity|Commodity|शेतमाल|उपज
My target prices|My target prices|माझे अपेक्षित भाव|मेरे लक्षित भाव
when price ≥|when price ≥|भाव यापेक्षा जास्त झाल्यास|भाव इससे अधिक होने पर
when price ≤|when price ≤|भाव यापेक्षा कमी झाल्यास|भाव इससे कम होने पर
₹ / quintal|₹ / quintal|₹ / क्विंटल|₹ / क्विंटल
Live mandi prices are not available: the administrator has not added a data.gov.in API key. No prices are shown rather than showing wrong ones.|Live mandi prices are not available: the administrator has not added a data.gov.in API key. No prices are shown rather than showing wrong ones.|बाजारभाव सेवा अजून सुरू केलेली नाही. चुकीचे भाव दाखवण्यापेक्षा काहीच दाखवत नाही.|मंडी भाव सेवा अभी शुरू नहीं है. गलत भाव दिखाने से बेहतर कुछ न दिखाना.
Group (crop / village / topic)|Group (crop / village / topic)|गट (पीक / गाव / विषय)|समूह (फसल / गाँव / विषय)
Only your name is shown. Do not post phone numbers or private documents.|Only your name is shown. Do not post phone numbers or private documents.|फक्त तुमचं नाव दिसेल. फोन नंबर किंवा खाजगी कागदपत्रे टाकू नका.|केवल आपका नाम दिखेगा. फोन नंबर या निजी दस्तावेज़ न डालें.
Answers|Answers|उत्तरे|उत्तर
Report|Report|तक्रार|रिपोर्ट
Block|Block|ब्लॉक|ब्लॉक
Reason|Reason|कारण|कारण
Contact support|Contact support|मदत मागा|सहायता माँगें
Season|Season|हंगाम|मौसम
Plants|Plants|झाडे|पौधे
Expected yield (kg)|Expected yield (kg)|अपेक्षित उत्पादन (किलो)|अनुमानित उपज (किलो)
Ownership|Ownership|मालकी|स्वामित्व
Dosage (as per label)|Dosage (as per label)|मात्रा (लेबलप्रमाणे)|मात्रा (लेबल अनुसार)
Weather|Weather|हवामान|मौसम
Value|Value|किंमत|मूल्य
All|All|सर्व|सभी
CSV डाउनलोड|CSV डाउनलोड|सीएसव्ही डाउनलोड|सीएसवी डाउनलोड
How do I record a spray?|How do I record a spray?|फवारणीची नोंद कशी करावी?|छिड़काव कैसे दर्ज करें?
Spray → New. Choose the crop, pick products from stock, enter tank counts. Stock is reduced and one expense is posted automatically.|Spray → New. Choose the crop, pick products from stock, enter tank counts. Stock is reduced and one expense is posted automatically.|फवारणी → नवीन. पीक निवडा, साठ्यातील औषध निवडा, टाकीची संख्या भरा. साठा कमी होतो आणि खर्च आपोआप नोंदतो.|छिड़काव → नया. फसल चुनें, स्टॉक से दवा चुनें, टंकी की संख्या भरें. स्टॉक घटता है और खर्च अपने-आप दर्ज होता है.
Why is the product cost not repeated in my P&L?|Why is the product cost not repeated in my P&L?|औषधाचा खर्च नफा-तोट्यात दोनदा का धरत नाही?|दवा का खर्च लाभ-हानि में दोबारा क्यों नहीं?
Product cost is counted once when you buy it. A spray only adds its labour/machine costs, so nothing is double counted.|Product cost is counted once when you buy it. A spray only adds its labour/machine costs, so nothing is double counted.|औषधाचा खर्च खरेदीच्या वेळी एकदाच धरला जातो. फवारणीत फक्त मजुरी व यंत्राचा खर्च धरतो.|दवा का खर्च खरीद के समय एक बार गिना जाता है. छिड़काव में केवल मज़दूरी व मशीन खर्च जुड़ता है.
Can I use the app without internet?|Can I use the app without internet?|इंटरनेटशिवाय ॲप वापरता येतं का?|क्या बिना इंटरनेट ऐप चलता है?
You can open the app shell and queue expense entries; they sync when you are online. Other changes need a connection.|You can open the app shell and queue expense entries; they sync when you are online. Other changes need a connection.|खर्चाची नोंद करून ठेवता येते, नेट आल्यावर ती पाठवली जाते. इतर कामांसाठी नेट लागतं.|खर्च दर्ज करके रख सकते हैं, नेट आने पर भेजा जाता है. बाकी कामों के लिए नेट चाहिए.
Is the AI advice reliable?|Is the AI advice reliable?|एआय चा सल्ला विश्वासार्ह आहे का?|क्या एआई की सलाह भरोसेमंद है?
AI answers are suggestions only. Pesticide doses and mixtures are never given — follow the product label and ask an agriculture expert.|AI answers are suggestions only. Pesticide doses and mixtures are never given — follow the product label and ask an agriculture expert.|एआय ची उत्तरे फक्त सूचना आहेत. औषधाची मात्रा दिली जात नाही. लेबल पाळा आणि तज्ञांना विचारा.|एआई के उत्तर केवल सुझाव हैं. दवा की मात्रा नहीं दी जाती. लेबल मानें और विशेषज्ञ से पूछें.
How are SMS messages sent?|How are SMS messages sent?|एसएमएस कसा पाठवला जातो?|एसएमएस कैसे भेजा जाता है?
The SMS composer opens your own phone's messaging app. You press send; we cannot know delivery.|The SMS composer opens your own phone's messaging app. You press send; we cannot know delivery.|तुमच्या फोनचं एसएमएस ॲप उघडतं. पाठवायचं तुम्हीच. पोहोचला का ते आम्हाला कळत नाही.|आपके फोन का एसएमएस ऐप खुलता है. भेजना आपको है. पहुँचा या नहीं, हमें पता नहीं चलता.
Where does weather and price data come from?|Where does weather and price data come from?|हवामान आणि भावाची माहिती कुठून येते?|मौसम और भाव की जानकारी कहाँ से आती है?
Weather from Open-Meteo, prices from the Government Open Data platform when the administrator has configured it. If unavailable, we show nothing rather than guess.|Weather from Open-Meteo, prices from the Government Open Data platform when the administrator has configured it. If unavailable, we show nothing rather than guess.|हवामान ओपन-मेटिओ वरून, भाव सरकारी ओपन डेटा वरून. माहिती नसेल तर अंदाजे काही दाखवत नाही.|मौसम ओपन-मेटिओ से, भाव सरकारी ओपन डेटा से. जानकारी न हो तो अनुमान से कुछ नहीं दिखाते.
How do I delete my account or export my data?|How do I delete my account or export my data?|खातं काढायचं किंवा डेटा डाउनलोड करायचा कसा?|खाता हटाना या डेटा डाउनलोड कैसे करें?
Open Privacy from the user menu: export gives a JSON file; deletion needs your password.|Open Privacy from the user menu: export gives a JSON file; deletion needs your password.|गोपनीयता पानावर डेटा डाउनलोड करता येतो. खातं काढायला पासवर्ड लागतो.|गोपनीयता पेज पर डेटा डाउनलोड होता है. खाता हटाने को पासवर्ड चाहिए.
Who can see my data?|Who can see my data?|माझा डेटा कोण पाहू शकतं?|मेरा डेटा कौन देख सकता है?
Only users in your own account and the roles you give them. Experts see farm figures only if you tick consent when asking.|Only users in your own account and the roles you give them. Experts see farm figures only if you tick consent when asking.|फक्त तुमच्या खात्यातील युजर. प्लॅटफॉर्म ॲडमिनच्या स्क्रीनवर तुमचा शेतीचा हिशोब दिसत नाही.|केवल आपके खाते के उपयोगकर्ता. प्लेटफ़ॉर्म एडमिन की स्क्रीन पर आपका खेती का हिसाब नहीं दिखता.
Enum.LandPreparation|Land Preparation|जमीन तयारी|खेत की तैयारी
Enum.Ploughing|Ploughing|नांगरणी|जुताई
Enum.Sowing|Sowing|पेरणी|बुवाई
Enum.Plantation|Plantation|लागवड|रोपण
Enum.Spraying|Spraying|फवारणी|छिड़काव
Enum.Fertilization|Fertilization|खत देणे|खाद देना
Enum.Irrigation|Irrigation|सिंचन|सिंचाई
Enum.Pruning|Pruning|छाटणी|छँटाई
Enum.Weeding|Weeding|निंदणी|निराई
Enum.Harvesting|Harvesting|काढणी|कटाई
Enum.Labour|Labour|मजुरी|मज़दूरी
Enum.EquipmentUsage|Equipment Usage|यंत्र वापर|मशीन उपयोग
Enum.Transportation|Transportation|वाहतूक|परिवहन
Enum.Other|Other|इतर|अन्य
Enum.AgriProducts|Agri Products|कृषी औषधे|कृषि दवाइयाँ
Enum.AgriProduct|Agri Product|कृषी औषध|कृषि दवा
Enum.Fertilizers|Fertilizers|खते|खाद
Enum.Fertilizer|Fertilizer|खत|खाद
Enum.Seeds|Seeds|बियाणे|बीज
Enum.Diesel|Diesel|डिझेल|डीज़ल
Enum.Electricity|Electricity|वीज|बिजली
Enum.EquipmentMaintenance|Equipment Maintenance|यंत्र दुरुस्ती|मशीन रखरखाव
Enum.LandRent|Land Rent|जमीन भाडे|भूमि किराया
Enum.LoanInterest|Loan Interest|कर्ज व्याज|ऋण ब्याज
Enum.Machinery|Machinery|यंत्रसामग्री|मशीनरी
Enum.Packaging|Packaging|पॅकिंग|पैकिंग
Enum.Storage|Storage|साठवणूक|भंडारण
Enum.Commission|Commission|कमिशन|कमीशन
Enum.Transport|Transport|वाहतूक|परिवहन
Enum.Insurance|Insurance|विमा|बीमा
Enum.Cash|Cash|रोख|नकद
Enum.Upi|UPI|यूपीआय|यूपीआय
Enum.Bank|Bank|बँक|बैंक
Enum.Cheque|Cheque|चेक|चेक
Enum.Credit|Credit|उधार|उधार
Enum.Expense|Expense|खर्च|खर्च
Enum.Income|Income|उत्पन्न|आय
Enum.Borewell|Borewell|बोअरवेल|बोरवेल
Enum.Canal|Canal|कालवा|नहर
Enum.Well|Well|विहीर|कुआँ
Enum.River|River|नदी|नदी
Enum.FarmPond|Farm Pond|शेततळे|खेत तालाब
Enum.Tanker|Tanker|टँकर|टैंकर
Enum.Drip|Drip|ठिबक|ड्रिप
Enum.Sprinkler|Sprinkler|तुषार|स्प्रिंकलर
Enum.Flood|Flood|पाटपाणी|बहाव
Enum.Fertigation|Fertigation|ठिबकमधून खत|फर्टिगेशन
Enum.Foliar|Foliar|पानांवर फवारणी|पर्ण छिड़काव
Enum.Chemical|Chemical|रासायनिक|रासायनिक
Enum.Organic|Organic|सेंद्रिय|जैविक
Enum.Compost|Compost|कंपोस्ट|कम्पोस्ट
Enum.Manure|Manure|शेणखत|गोबर खाद
Enum.Micronutrient|Micronutrient|सूक्ष्म अन्नद्रव्य|सूक्ष्म पोषक
Enum.WaterSoluble|Water Soluble|विद्राव्य खत|घुलनशील खाद
Enum.Owned|Owned|स्वतःची|अपनी
Enum.Leased|Leased|भाडेपट्टा|पट्टे पर
Enum.Rented|Rented|भाड्याची|किराये की
Enum.Agricultural|Agricultural|शेती कर्ज|कृषि ऋण
Enum.Private|Private|खाजगी|निजी
Enum.SupplierCredit|Supplier Credit|दुकानदार उधारी|दुकानदार उधार
Enum.Direct|Direct|थेट विक्री|सीधी बिक्री
Enum.Trader|Trader|व्यापारी|व्यापारी
Enum.Wholesale|Wholesale|घाऊक|थोक
Enum.Retail|Retail|किरकोळ|खुदरा
Enum.MarketCommittee|Market Committee|बाजार समिती|मंडी समिति
Enum.Cow|Cow|गाय|गाय
Enum.Buffalo|Buffalo|म्हैस|भैंस
Enum.Goat|Goat|शेळी|बकरी
Enum.Sheep|Sheep|मेंढी|भेड़
Enum.Vaccination|Vaccination|लसीकरण|टीकाकरण
Enum.Treatment|Treatment|उपचार|इलाज
Enum.Visit|Visit|डॉक्टर भेट|डॉक्टर विज़िट
Enum.Breeding|Breeding|पैदास|प्रजनन
Enum.Feeding|Feeding|खाद्य|आहार
Enum.Bug|Bug|त्रुटी|त्रुटि
Enum.FeatureRequest|Feature Request|नवीन सुविधा|नई सुविधा
Enum.Feedback|Feedback|अभिप्राय|सुझाव
Enum.Support|Support|मदत|सहायता
Enum.Land|Land|जमीन|भूमि
Enum.SevenTwelve|7/12 extract|७/१२ उतारा|7/12 दस्तावेज़
Enum.Bill|Bill|बिल|बिल
Enum.PurchaseInvoice|Purchase Invoice|खरेदी पावती|खरीद रसीद
Enum.SalesInvoice|Sales Invoice|विक्री पावती|बिक्री रसीद
Enum.Loan|Loan|कर्ज|ऋण
Enum.SoilReport|Soil Report|माती अहवाल|मिट्टी रिपोर्ट
Enum.WaterReport|Water Report|पाणी अहवाल|पानी रिपोर्ट
Enum.FarmPhoto|Farm Photo|शेताचा फोटो|खेत का फोटो
F.Department|Department|विभाग|विभाग
F.Description|Details|तपशील|विवरण
F.Eligibility|Eligibility|पात्रता|पात्रता
F.DocumentsRequired|Documents required|लागणारी कागदपत्रे|आवश्यक दस्तावेज़
F.District|District|जिल्हा|जिला
F.IsActive|Active|चालू|सक्रिय
F.Breed|Breed|जात|नस्ल
F.BirthDate|Birth date|जन्म तारीख|जन्म तारीख
F.FatPercent|Fat %|फॅट %|फैट %
F.SoldLitres|Sold litres|विकलेले लिटर|बेचे गए लीटर
F.RatePerLitre|Rate per litre|दर प्रति लिटर|दर प्रति लीटर
F.NextDue|Next due|पुढील तारीख|अगली तारीख
F.PlotId|Plot|प्लॉट|प्लॉट
F.OrganicCarbon|Organic carbon %|सेंद्रिय कर्ब %|जैविक कार्बन %
F.Nitrogen|Nitrogen (N)|नत्र (N)|नाइट्रोजन (N)
F.Phosphorus|Phosphorus (P)|स्फुरद (P)|फॉस्फोरस (P)
F.Potassium|Potassium (K)|पालाश (K)|पोटाश (K)
F.Micronutrients|Micronutrients|सूक्ष्म अन्नद्रव्ये|सूक्ष्म पोषक तत्व
F.Observations|Expert observations|तज्ञांचे निरीक्षण|विशेषज्ञ टिप्पणी
F.NextTestDate|Next test due|पुढील तपासणी|अगली जाँच
Add a farm first.|Add a farm first.|आधी शेत जोडा.|पहले खेत जोड़ें.
Add latitude/longitude to a farm to see its forecast.|Add latitude/longitude to a farm to see its forecast.|अंदाज पाहायला शेताचे अक्षांश/रेखांश भरा.|पूर्वानुमान के लिए खेत का अक्षांश/देशांतर भरें.
Sms.Info|This opens your phone’s own SMS app with the message filled in; you press send. KrushiMitra cannot know whether a message was delivered, so statuses below only say what you reported.|तुमच्या फोनचं एसएमएस ॲप संदेश भरून उघडतं; पाठवायचं तुम्हीच. संदेश पोहोचला का ते आम्हाला कळत नाही.|आपके फोन का एसएमएस ऐप संदेश के साथ खुलता है; भेजना आपको है. संदेश पहुँचा या नहीं, हमें पता नहीं चलता.
Sms.Today|Today:|आज:|आज:
Ask an expert|Ask an expert|तज्ञांना विचारा|विशेषज्ञ से पूछें
Push.Heading|Phone notifications|फोनवर नोटिफिकेशन|फोन पर सूचनाएँ
Push.Intro|Get reminders even when the phone is locked: spraying, today’s spending, instalments, weather and government schemes. Amounts can be visible on the lock screen.|फोन लॉक असला तरी आठवणी मिळतील: फवारणी, आजचा खर्च, हप्ते, हवामान आणि सरकारी योजना. रकमा लॉक स्क्रीनवर दिसू शकतात.|फोन लॉक होने पर भी याद दिलाएँगे: छिड़काव, आज का खर्च, किस्त, मौसम और सरकारी योजनाएँ. रकम लॉक स्क्रीन पर दिख सकती है.
Push.TurnOn|Turn on notifications|नोटिफिकेशन चालू करा|सूचनाएँ चालू करें
Push.TurnOff|Turn off on this device|या फोनवर बंद करा|इस फोन पर बंद करें
Push.Test|Send a test|चाचणी पाठवा|परीक्षण भेजें
Push.IsOn|Notifications are on for this device.|या फोनवर नोटिफिकेशन चालू आहेत.|इस फोन पर सूचनाएँ चालू हैं.
Push.Unsupported|This browser cannot receive notifications. Use Chrome over an https address; on iPhone first add the app to the Home Screen.|या ब्राउझरवर नोटिफिकेशन येत नाहीत. https पत्त्यावर Chrome वापरा; iPhone वर आधी ॲप Home Screen वर जोडा.|इस ब्राउज़र पर सूचनाएँ नहीं आतीं. https पते पर Chrome उपयोग करें; iPhone पर पहले ऐप होम स्क्रीन पर जोड़ें.
Push.Blocked|Notifications are blocked. Allow them in the browser’s site settings.|नोटिफिकेशन ब्लॉक आहेत. ब्राउझरच्या साइट सेटिंगमधून परवानगी द्या.|सूचनाएँ ब्लॉक हैं. ब्राउज़र की साइट सेटिंग में अनुमति दें.
Push.EnableFailed|Could not turn on notifications on this device.|या फोनवर नोटिफिकेशन चालू करता आले नाहीत.|इस फोन पर सूचनाएँ चालू नहीं हो सकीं.
Push.Which|Which notifications do you want?|कोणती नोटिफिकेशन हवीत?|कौन सी सूचनाएँ चाहिए?
Push.Group.spray|Spraying|फवारणी|छिड़काव
Push.Group.expense|Daily spending|रोजचा खर्च|रोज़ का खर्च
Push.Group.due|Instalments, dues and stock|हप्ते, देणी आणि साठा|किस्त, देनदारी और स्टॉक
Push.Group.weather|Weather|हवामान|मौसम
Push.Group.scheme|Government schemes|सरकारी योजना|सरकारी योजनाएँ
Push.Group.price|Market price|बाजारभाव|मंडी भाव
Push.TestBody|This is a test notification.|ही चाचणी नोटिफिकेशन आहे.|यह परीक्षण सूचना है.
Push.TestSent|Sent. It should appear in a few seconds.|पाठवलं. काही सेकंदात दिसेल.|भेज दिया. कुछ सेकंड में दिखेगा.
Push.TestFailed|Could not send. Check the internet connection and turn notifications on again.|पाठवता आलं नाही. इंटरनेट तपासा आणि नोटिफिकेशन पुन्हा चालू करा.|भेज नहीं सके. इंटरनेट जाँचें और सूचनाएँ दोबारा चालू करें.
Push.Many|You have {0} new reminders.|तुमच्यासाठी {0} नवीन आठवणी आहेत.|आपके लिए {0} नए रिमाइंडर हैं.
Push.SprayTomorrow|Spraying due tomorrow|उद्या फवारणी आहे|कल छिड़काव है
Push.SprayToday|Spraying due today|आज फवारणी आहे|आज छिड़काव है
Push.SprayBody|{0}: spray date {1}|{0}: फवारणी तारीख {1}|{0}: छिड़काव तारीख {1}
Push.DayTitle|Today’s spending|आजचा एकूण खर्च|आज का कुल खर्च
Push.DayBody|You spent ₹{0} today.|आज ₹{0} खर्च झाला.|आज ₹{0} खर्च हुआ.
Push.LowStock|Low stock|साठा कमी आहे|स्टॉक कम है
Push.LowStockBody|{0}: {1} left (minimum {2})|{0}: {1} शिल्लक (किमान {2})|{0}: {1} बचा (न्यूनतम {2})
Push.EmiSoon|Loan instalment due soon|कर्जाचा हप्ता जवळ आला|ऋण की किस्त नज़दीक है
Push.EmiOverdue|Loan instalment overdue|कर्जाचा हप्ता थकला आहे|ऋण की किस्त बकाया है
Push.EmiBody|{0}: ₹{1}, due {2}|{0}: ₹{1}, तारीख {2}|{0}: ₹{1}, तारीख {2}
Push.Insurance|Insurance expiring|विमा संपत आहे|बीमा समाप्त हो रहा है
Push.InsuranceBody|Policy {0} ends {1}|पॉलिसी {0}, शेवट {1}|पॉलिसी {0}, समाप्ति {1}
Push.Vet|Animal vaccination / treatment due|जनावराचं लसीकरण / उपचार|पशु टीकाकरण / इलाज
Push.Lab|Soil / water test due|माती / पाणी तपासणी|मिट्टी / पानी जाँच
Push.DueOn|Date: {0}|तारीख: {0}|तारीख: {0}
Push.Unpaid|Payment pending for over 30 days|३० दिवसांहून जास्त बाकी|30 दिन से ज़्यादा बाकी
Push.UnpaidBody|₹{0} pending since {1}|₹{0} बाकी, {1} पासून|₹{0} बाकी, {1} से
Push.SchemeNew|New government scheme|नवीन सरकारी योजना|नई सरकारी योजना
Push.SchemeDeadline|Scheme deadline is near|योजनेची अंतिम तारीख जवळ आली|योजना की अंतिम तारीख नज़दीक
Push.Price|Target price reached|अपेक्षित भाव मिळतोय|लक्षित भाव मिल रहा है
quintal|quintal|क्विंटल|क्विंटल
Chat.Title|KrushiMitra AI|कृषिमित्र एआय|कृषिमित्र एआई
Chat.Sub|Your farming helper|तुमचा शेती मदतनीस|आपका खेती सहायक
Chat.Hello|Hello! Ask me about farming or your own records. Always follow the product label and an expert for any chemical.|नमस्कार! शेतीबद्दल किंवा तुमच्या हिशोबाबद्दल विचारा. औषधासाठी नेहमी लेबल आणि तज्ञांचा सल्ला पाळा.|नमस्ते! खेती या अपने हिसाब के बारे में पूछें. दवा के लिए हमेशा लेबल और विशेषज्ञ की सलाह मानें.
Chat.Q1|What is my total expense this month?|या महिन्यात माझा एकूण खर्च किती?|इस महीने मेरा कुल खर्च कितना है?
Chat.Q2|Which crop is most profitable?|कोणत्या पिकात सर्वाधिक नफा?|सबसे अधिक लाभ किस फसल में?
Chat.Q3|How should I care for pomegranate now?|आता डाळिंबाची काळजी कशी घ्यावी?|अभी अनार की देखभाल कैसे करें?
Chat.Thinking|Thinking…|विचार करतोय…|सोच रहा हूँ…
Chat.Failed|The AI could not answer just now. Please try again shortly.|एआय सध्या उत्तर देऊ शकला नाही. थोड्या वेळाने पुन्हा विचारा.|एआई अभी उत्तर नहीं दे सका. थोड़ी देर बाद पूछें.
Chat.NotConfigured|AI is not set up yet. I can answer only questions about your own records.|एआय अजून जोडलेलं नाही. सध्या फक्त तुमच्या नोंदींबद्दल उत्तर देऊ शकतो.|एआई अभी जुड़ा नहीं है. अभी केवल आपके रिकॉर्ड के बारे में बता सकता हूँ.
Chat.Limit|This month’s AI limit for your plan is used up.|तुमच्या प्लॅनची या महिन्याची एआय मर्यादा संपली आहे.|आपके प्लान की इस महीने की एआई सीमा पूरी हो गई.
Chat.Empty|Please type a question.|कृपया प्रश्न लिहा.|कृपया सवाल लिखें.
Acc.Vet|Veterinary doctor|पशुवैद्य डॉक्टर|पशु चिकित्सक
Nav.Vets|Veterinary doctors|पशुवैद्य डॉक्टर|पशु चिकित्सक
Adm.Verify|Verification|तपासणी व मंजुरी|सत्यापन
Vet.Profile|My doctor profile|माझी डॉक्टर प्रोफाईल|मेरी डॉक्टर प्रोफ़ाइल
Vet.Verified|Verified|तपासलेले|सत्यापित
Vet.Waiting|Waiting|प्रतीक्षेत|प्रतीक्षा में
Vet.Approve|Approve|मंजूर करा|स्वीकृत करें
Vet.Revoke|Withdraw approval|मंजुरी काढा|स्वीकृति हटाएँ
Vet.Fee|Visit fee|भेट फी|विज़िट शुल्क
Vet.HomeVisit|Home visit available|घरी / गोठ्यात येतात|घर / गोशाला आते हैं
Vet.RegNo|Registration number|नोंदणी क्रमांक|पंजीकरण संख्या
Vet.Call|Call|फोन करा|कॉल करें
Vet.MyPlace|My village|माझे ठिकाण|मेरा स्थान
Vet.InTaluka|Whole taluka|पूर्ण तालुका|पूरी तहसील
Vet.InVillage|Only my village|फक्त माझे गाव|केवल मेरा गाँव
Vet.None|No approved doctor is registered in your area yet.|तुमच्या भागात अजून मंजूर डॉक्टरची नोंद नाही.|आपके क्षेत्र में अभी कोई स्वीकृत डॉक्टर दर्ज नहीं है.
Vet.NeedPlace|Enter your taluka and district to see doctors near you.|जवळचे डॉक्टर पाहण्यासाठी तालुका आणि जिल्हा भरा.|पास के डॉक्टर देखने के लिए तहसील और जिला भरें.
Vet.Note|Doctors enter their own details; an admin approves them before they are shown. Confirm the fee and visit time on the phone.|डॉक्टर स्वतः माहिती भरतात आणि ॲडमिनच्या मंजुरीनंतर दिसते. फी आणि वेळ फोनवर विचारून घ्या.|डॉक्टर स्वयं जानकारी भरते हैं और एडमिन की स्वीकृति के बाद दिखती है. शुल्क और समय फोन पर पूछ लें.
Vet.Nearby|Veterinary doctors near you|तुमच्या जवळचे पशुवैद्य|आपके पास के पशु चिकित्सक
Vet.All|See all doctors|सर्व डॉक्टर पहा|सभी डॉक्टर देखें
Vet.HomeSub|Your profile and udhari vahi|तुमची प्रोफाईल आणि उधारी वही|आपकी प्रोफ़ाइल और उधार बही
Vet.FillProfile|Fill your profile so farmers can find you.|शेतकऱ्यांना दिसण्यासाठी प्रोफाईल भरा.|किसानों को दिखने के लिए प्रोफ़ाइल भरें.
Vet.NotListed|Your number is hidden. Tick the consent box in your profile to be shown to farmers.|तुमचा नंबर लपलेला आहे. शेतकऱ्यांना दिसण्यासाठी प्रोफाईलमध्ये संमती द्या.|आपका नंबर छिपा है. किसानों को दिखने के लिए प्रोफ़ाइल में सहमति दें.
Vet.Pending|Waiting for admin approval. Farmers will see you after that.|ॲडमिनच्या मंजुरीची वाट पाहत आहे. त्यानंतर शेतकऱ्यांना दिसाल.|एडमिन की स्वीकृति बाकी है. उसके बाद किसानों को दिखेंगे.
Vet.Live|Farmers can now see you in|आता शेतकऱ्यांना तुम्ही दिसता:|अब किसानों को आप दिखते हैं:
Vet.Customers|Customers|ग्राहक|ग्राहक
Vet.Qualification|Qualification|शिक्षण|योग्यता
Vet.Clinic|Clinic name|दवाखान्याचे नाव|क्लिनिक का नाम
Vet.Address|Address|पत्ता|पता
Vet.Timings|Timings|वेळ|समय
Vet.Services|Services|सेवा|सेवाएँ
Vet.ProfileNote|Changing your name, phone, qualification or registration number sends the profile for approval again.|नाव, फोन, शिक्षण किंवा नोंदणी क्रमांक बदलल्यास पुन्हा मंजुरी लागेल.|नाम, फोन, योग्यता या पंजीकरण संख्या बदलने पर दोबारा स्वीकृति लगेगी.
Vet.Consent|I agree to show my name and phone number to farmers in my taluka.|माझ्या तालुक्यातील शेतकऱ्यांना माझे नाव व फोन नंबर दाखवायला माझी संमती आहे.|मेरी तहसील के किसानों को मेरा नाम और फोन नंबर दिखाने की सहमति है.
Vw.NewBill|New treatment bill|नवीन उपचार / बिल|नया इलाज / बिल
Vw.Bills|Treatments and bills|उपचार आणि बिले|इलाज और बिल
Vw.Bill|Bill|बिल|बिल
Vw.Farmer|Farmer|शेतकरी|किसान
Vw.Illness|Animal and illness|जनावर आणि आजार|पशु और रोग
Vw.Disease|Disease|आजार|रोग
Vw.Treatment|Treatment given|काय उपचार केला|क्या इलाज किया
Vw.MedicinesUsed|Medicines used|वापरलेली औषधे|उपयोग की गई दवाएँ
Vw.Medicine|Medicine|औषध / गोळी|दवा / गोली
Vw.Choose|Choose|निवडा|चुनें
Vw.Qty|Quantity|नग|मात्रा
Vw.Rate|Rate|दर|दर
Vw.Amount|Amount|रक्कम|राशि
Vw.AddMedicine|Add another medicine|आणखी औषध|और दवा
Vw.NewMedicine|New medicine name|नवीन औषधाचे नाव|नई दवा का नाम
Vw.Money|Charges|खर्च आणि पैसे|खर्च और भुगतान
Vw.PaidNow|Paid now|आत्ता दिले|अभी दिया
Vw.Total|Total|एकूण|कुल
Vw.Balance|Balance|बाकी|बाकी
Vw.PaidFull|Paid|पूर्ण भरले|पूरा भुगतान
Vw.ToKhata|Add the balance to udhari vahi|बाकी रक्कम उधारी वहीत जोडा|बाकी रकम उधार बही में जोड़ें
Vw.Search|Farmer, disease, village|शेतकरी, आजार, गाव|किसान, रोग, गाँव
Vw.Print|Print bill|बिल प्रिंट करा|बिल प्रिंट करें
Vw.DeleteBill|Delete bill|बिल काढा|बिल हटाएँ
Vw.PaidTooMuch|Paid amount is more than the total.|दिलेली रक्कम एकूणपेक्षा जास्त आहे.|दी गई राशि कुल से अधिक है.
Vw.Purchases|Medicine purchases|औषध खरेदी|दवा खरीद
Vw.Supplier|Bought from|कोणाकडून घेतले|किससे खरीदा
Vw.OrNew|or a new medicine|किंवा नवीन औषध|या नई दवा
Vw.FormLabel|Type|प्रकार|प्रकार
Vw.BuyRate|Purchase rate|खरेदी दर|खरीद दर
Vw.SellRate|Selling rate|विक्री दर|बिक्री दर
Vw.PurchaseNote|Any unpaid amount is added to udhari vahi as money you owe the supplier.|न दिलेली रक्कम उधारी वहीत पुरवठादाराचे देणे म्हणून जोडली जाते.|बकाया राशि उधार बही में आपूर्तिकर्ता को देय के रूप में जुड़ती है.
Vw.CheckPurchase|Choose a medicine, enter the supplier and quantity; paid cannot exceed the total.|औषध, पुरवठादार आणि नग भरा. दिलेली रक्कम एकूणपेक्षा जास्त नसावी.|दवा, आपूर्तिकर्ता और मात्रा भरें. भुगतान कुल से अधिक न हो.
Vw.Stocks|Medicine stock|औषध साठा|दवा स्टॉक
Vw.Stock|Stock|साठा|स्टॉक
Vw.Form.Tablet|Tablet|गोळी|गोली
Vw.Form.Bolus|Bolus|मोठी गोळी|बोलस
Vw.Form.Injection|Injection|इंजेक्शन|इंजेक्शन
Vw.Form.Liquid|Liquid|पातळ औषध|तरल दवा
Vw.Form.Powder|Powder|पावडर|पाउडर
Vw.Form.Ointment|Ointment|मलम|मलहम
Vw.Form.Vaccine|Vaccine|लस|टीका
Vw.Form.Other|Other|इतर|अन्य
Vw.Request|Request a visit|भेट विनंती करा|विज़िट अनुरोध करें
Vw.Requests|Visit requests|भेट विनंत्या|विज़िट अनुरोध
Vw.MyRequests|My requests|माझ्या विनंत्या|मेरे अनुरोध
Vw.When|Which day|कोणत्या दिवशी|किस दिन
Vw.Problem|What is the problem|काय त्रास आहे|क्या परेशानी है
Vw.Urgent|In an emergency, phone the doctor directly. A request may be seen late.|तातडी असल्यास डॉक्टरला थेट फोन करा. विनंती उशिरा पाहिली जाऊ शकते.|आपात स्थिति में डॉक्टर को सीधे फोन करें. अनुरोध देर से दिख सकता है.
Vw.Send|Send request|विनंती पाठवा|अनुरोध भेजें
Vw.Sent|The request is in the doctor's app. You can also send it as an SMS from your phone.|विनंती डॉक्टरच्या ॲपमध्ये पोहोचली. तुमच्या फोनवरून एसएमएस ही पाठवू शकता.|अनुरोध डॉक्टर के ऐप में पहुँच गया. अपने फोन से एसएमएस भी भेज सकते हैं.
Vw.SendSms|Send SMS|एसएमएस पाठवा|एसएमएस भेजें
Vw.CancelRequest|Cancel request|विनंती रद्द करा|अनुरोध रद्द करें
Vw.Accept|Accept|स्वीकारा|स्वीकारें
Vw.Reject|Refuse|नाकारा|अस्वीकार
Vw.ReplyHint|Time of arrival or note|येण्याची वेळ किंवा निरोप|आने का समय या संदेश
Vw.NewRequest|New visit request|नवीन भेट विनंती|नया विज़िट अनुरोध
Vw.Accepted|The doctor accepted your request|डॉक्टरांनी विनंती स्वीकारली|डॉक्टर ने अनुरोध स्वीकार किया
Vw.Rejected|The doctor cannot come|डॉक्टर येऊ शकणार नाहीत|डॉक्टर नहीं आ सकेंगे
Vw.Cancelled|A visit request was cancelled|भेट विनंती रद्द झाली|विज़िट अनुरोध रद्द हुआ
Vw.TooMany|You already have open requests with this doctor.|या डॉक्टरकडे तुमच्या विनंत्या आधीच बाकी आहेत.|इस डॉक्टर के पास आपके अनुरोध पहले से बाकी हैं.
Vw.Status.Requested|Waiting|प्रतीक्षेत|प्रतीक्षा में
Vw.Status.Accepted|Accepted|स्वीकारली|स्वीकृत
Vw.Status.Rejected|Refused|नाकारली|अस्वीकृत
Vw.Status.Done|Done|पूर्ण|पूर्ण
Vw.Status.Cancelled|Cancelled|रद्द|रद्द
Vw.Today|Today|आज|आज
Vw.Month|This month|या महिन्यात|इस महीने
Vw.Treated|Animals treated|उपचार केले|इलाज किए
Vw.Collected|Money received|जमा रक्कम|प्राप्त राशि
Vw.D1|Foot and mouth disease|लाळ खुरकूत|खुरपका-मुंहपका
Vw.D2|Haemorrhagic septicaemia|घटसर्प|गलघोंटू
Vw.D3|Black quarter|फऱ्या|लंगड़ा बुखार
Vw.D4|Mastitis|कासदाह (मस्टायटीस)|थनैला
Vw.D5|Bloat|पोटफुगी|अफारा
Vw.D6|Fever|ताप|बुखार
Vw.D7|Worm infestation|जंत|पेट के कीड़े
Vw.D8|Ticks|गोचीड|किलनी
Vw.D9|Milk fever|दुग्धज्वर|दुग्ध ज्वर
Vw.D10|Diarrhoea|हगवण|दस्त
Vw.D11|Wound|जखम|घाव
Vw.D12|Lumpy skin disease|लम्पी त्वचा रोग|लम्पी त्वचा रोग
Vw.D13|Pregnancy check|गाभण तपासणी|गर्भ जाँच
Vw.D14|Vaccination|लसीकरण|टीकाकरण
Vw.FindMedicine|Type to search a medicine|औषध शोधा (नाव टाइप करा)|दवा खोजें (नाम लिखें)
Vw.NotFound|Not found. Add it as a new medicine.|सापडले नाही. नवीन औषध म्हणून जोडा.|नहीं मिली. नई दवा के रूप में जोड़ें.
Push.VisitTomorrow|Doctor visit tomorrow|उद्या डॉक्टरांची भेट आहे|कल डॉक्टर की विज़िट है
Push.VisitTomorrowVet|You have a visit tomorrow|उद्या भेट द्यायची आहे|कल विज़िट करनी है
Push.VisitPending|Not yet accepted|अजून स्वीकारलेली नाही|अभी स्वीकार नहीं हुई
Push.VetDayTitle|Today's total billing|आजचे एकूण बिल|आज का कुल बिल
Push.VetDayBody|Treatments {0} · Billed ₹{1} · Received ₹{2} · Balance ₹{3}|उपचार {0} · बिल ₹{1} · जमा ₹{2} · बाकी ₹{3}|इलाज {0} · बिल ₹{1} · प्राप्त ₹{2} · बाकी ₹{3}
Vc.FollowUps|Next check-ups|पुढच्या तपासण्या|अगली जाँच
Vc.FollowNote|Set the next date while making a bill. You are reminded; so is the farmer, if they have asked you for a visit from the app.|बिल करताना पुढची तारीख टाका. तुम्हाला आठवण येईल; शेतकऱ्याने ॲपमधून तुमच्याकडे भेट विनंती केली असेल तर त्यांनाही.|बिल बनाते समय अगली तारीख डालें. आपको याद दिलाया जाएगा; किसान ने ऐप से विज़िट माँगी हो तो उन्हें भी.
Vc.Overdue|Overdue|तारीख गेली|तारीख निकल गई
Vc.Next|Next check-up / vaccination|पुढची तपासणी / लसीकरण|अगली जाँच / टीकाकरण
Vc.Purpose|For what|कशासाठी|किसलिए
Vc.PurposeHint|e.g. second dose, check the wound|उदा. दुसरा डोस, जखम तपासणे|जैसे दूसरी खुराक, घाव जाँच
Vc.FollowToday|Check-up is today|आज तपासणी आहे|आज जाँच है
Vc.FollowTomorrow|Check-up is tomorrow|उद्या तपासणी आहे|कल जाँच है
Vc.Ai|Insemination records|कृत्रिम रेतन|कृत्रिम गर्भाधान
Vc.AiDate|Insemination date|रेतन तारीख|गर्भाधान तारीख
Vc.AiNote|The pregnancy check (after 90 days) and calving dates are estimates worked out from the insemination date.|गाभण तपासणी (९० दिवसांनी) आणि विण्याची तारीख रेतन तारखेवरून काढलेल्या अंदाजे तारखा आहेत.|गर्भ जाँच (90 दिन बाद) और ब्याने की तारीख अनुमानित हैं.
Vc.Semen|Bull / semen number|वळू / वीर्य क्रमांक|सांड / वीर्य क्रमांक
Vc.CheckDate|Pregnancy check|गाभण तपासणी|गर्भ जाँच
Vc.Calving|Expected calving|विण्याची अंदाजे तारीख|ब्याने की अनुमानित तारीख
Vc.CheckDue|Pregnancy check is due|गाभण तपासणीची वेळ आली|गर्भ जाँच का समय
Vc.CalvingDue|Calving is near|विण्याची तारीख जवळ आली|ब्याने का समय पास है
Vc.CheckAi|Enter the farmer name and a date within the last year.|शेतकऱ्याचं नाव आणि गेल्या वर्षभरातली तारीख भरा.|किसान का नाम और पिछले एक साल की तारीख भरें.
Vc.R.Waiting|Waiting for check|तपासणी बाकी|जाँच बाकी
Vc.R.Pregnant|Pregnant|गाभण|गाभिन
Vc.R.NotPregnant|Not pregnant|गाभण नाही|गाभिन नहीं
Vc.R.Calved|Calved|व्याली|ब्या गई
Vc.History|Animal history|जनावराचा इतिहास|पशु का इतिहास
Vc.HistoryHint|Farmer name, phone or ear tag|शेतकरी, मोबाईल किंवा कान क्रमांक|किसान, मोबाइल या कान क्रमांक
Vc.Dues|Money to collect|बाकी वसुली|बकाया वसूली
Vc.Days|Unpaid for {0} days|{0} दिवसांपासून बाकी|{0} दिन से बाकी
Vc.Received|Enter money received|पैसे जमा नोंदवा|भुगतान दर्ज करें
Vc.DueMessage|Hello {0}, ₹{1} is pending for veterinary treatment. Please pay when convenient.|नमस्कार {0}, जनावरांच्या उपचाराचे ₹{1} बाकी आहेत. सोयीने जमा करावेत.|नमस्ते {0}, पशु इलाज के ₹{1} बाकी हैं. कृपया सुविधा से जमा करें.
Vc.Report|Monthly report|महिन्याचा अहवाल|मासिक रिपोर्ट
Vc.Show|Show|दाखवा|दिखाएँ
Vc.Net|Billing minus purchases|बिल वजा खरेदी|बिल घटा खरीद
Vc.NetNote|This is not exact profit: medicine bought this month may be used later, and travel and other costs are not included.|हा नेमका नफा नाही: या महिन्यात घेतलेलं औषध पुढे वापरलं जाऊ शकतं, आणि प्रवास व इतर खर्च यात नाहीत.|यह सटीक मुनाफ़ा नहीं है: इस महीने खरीदी दवा बाद में लग सकती है, और यात्रा व अन्य खर्च शामिल नहीं हैं.
Vc.TopDiseases|Most common diseases|जास्त आढळलेले आजार|सबसे आम रोग
Vc.TopMedicines|Most used medicines|जास्त वापरलेली औषधे|सबसे ज़्यादा उपयोग दवाएँ
Vc.Expiry|Expiry date|एक्सपायरी तारीख|एक्सपायरी तारीख
Vc.ExpirySoon|Medicine is near expiry|औषधाची मुदत संपत आली|दवा की एक्सपायरी पास है
Vc.Cleared|Removed from stock|साठ्यातून काढले|स्टॉक से हटाई
Vc.MinStock|Warn when stock reaches|साठा इतका झाल्यावर सूचना|स्टॉक इतना होने पर सूचना
Vc.Speak|Speak|बोलून लिहा|बोलकर लिखें
Vc.Photo|Photo of the animal (optional)|जनावराचा फोटो (ऐच्छिक)|पशु की फोटो (वैकल्पिक)
Vc.BadPhoto|Choose a JPG, PNG or WebP photo up to 4 MB.|४ एमबी पर्यंतचा JPG, PNG किंवा WebP फोटो निवडा.|4 एमबी तक की JPG, PNG या WebP फोटो चुनें.
Vc.DraftFound|An unsaved bill is on this phone.|या फोनवर जतन न झालेलं बिल आहे.|इस फोन पर बिना सहेजा बिल है.
Vc.DraftLoad|Bring it back|परत भरा|वापस भरें
Vc.Offline|No internet. What you typed is kept on this phone; press Save again when the internet is back.|इंटरनेट नाही. भरलेली माहिती या फोनवर जपली आहे; नेट आल्यावर पुन्हा जतन करा दाबा.|इंटरनेट नहीं है. भरी जानकारी इस फोन पर रखी है; नेट आने पर फिर सहेजें दबाएँ.
Vd.Title|Doctor accounts|डॉक्टर खाते|डॉक्टर खाता
Vd.Paid|Paid|जमा|जमा
Vd.PaidThen|Paid with the bill|बिलाच्या वेळी जमा|बिल के समय जमा
Vd.Registered|Doctors in the app|ॲपमधील डॉक्टर|ऐप के डॉक्टर
Vd.Other|Other doctors (you write it)|इतर डॉक्टर (तुम्ही नोंद करा)|अन्य डॉक्टर (आप दर्ज करें)
Vd.NoneYet|No bill from a doctor yet.|अजून कोणत्याही डॉक्टरचं बिल नाही.|अभी किसी डॉक्टर का बिल नहीं है.
Vd.NoPhone|Bills are matched by your mobile number. Your account has no number, or another account uses the same one.|बिले तुमच्या मोबाईल नंबरवरून जुळतात. तुमच्या खात्यात नंबर नाही, किंवा तोच नंबर दुसऱ्या खात्यातही आहे.|बिल आपके मोबाइल नंबर से जुड़ते हैं. आपके खाते में नंबर नहीं है, या वही नंबर दूसरे खाते में भी है.
Vd.AddNote|Is your doctor not in the app? Add them and keep the account yourself.|तुमचे डॉक्टर ॲपमध्ये नाहीत? त्यांचं नाव जोडा आणि हिशोब स्वतः ठेवा.|आपके डॉक्टर ऐप में नहीं हैं? उनका नाम जोड़ें और हिसाब खुद रखें.
Vd.AddDoctor|Add doctor|डॉक्टर जोडा|डॉक्टर जोड़ें
Vd.Services|Service history|सेवा इतिहास|सेवा इतिहास
Vd.Later|Later entries|नंतरच्या नोंदी|बाद की प्रविष्टियाँ
Vd.ReadOnly|This is from the doctor's records. If something is wrong, tell the doctor.|ही माहिती डॉक्टरांच्या नोंदीतून आहे. चूक असल्यास डॉक्टरांना सांगा.|यह डॉक्टर के रिकॉर्ड से है. गलती हो तो डॉक्टर को बताएँ.
Vd.BillAmount|Bill amount|बिलाची रक्कम|बिल राशि
Vd.For|For what|कशासाठी|किसलिए
Vd.Edit|Correct or delete an entry in udhari vahi|उधारी वहीत नोंद दुरुस्त करा किंवा काढा|उधार बही में प्रविष्टि सुधारें या हटाएँ
Vd.NewBill|New bill from your doctor|डॉक्टरांचं नवीन बिल|डॉक्टर का नया बिल
Khata.KindDoctor|Doctor|डॉक्टर|डॉक्टर
Sub.Locked|A subscription is needed to use the app. Choose a plan below. Your records are safe.|ॲप वापरण्यासाठी subscription आवश्यक आहे. खालील प्लॅन निवडा. तुमच्या नोंदी सुरक्षित आहेत.|ऐप उपयोग करने के लिए सदस्यता ज़रूरी है. नीचे प्लान चुनें. आपके रिकॉर्ड सुरक्षित हैं.
Sub.Trial|Free trial: everything is open until {0}.|मोफत trial: {0} पर्यंत सगळ्या सुविधा चालू आहेत.|मुफ़्त ट्रायल: {0} तक सभी सुविधाएँ चालू हैं.
Sub.Grant|Activate (paid offline)|चालू करा (बाहेर पैसे मिळाले)|चालू करें (बाहर भुगतान मिला)
Veterinary doctor|Veterinary doctor|पशुवैद्य डॉक्टर|पशु चिकित्सक
Th.Title|My theme|माझी थीम|मेरी थीम
Th.Note|This changes the app only for you, on every phone or computer you sign in to.|हा बदल फक्त तुमच्यासाठी आहे, आणि तुम्ही लॉगिन कराल त्या प्रत्येक फोन किंवा संगणकावर दिसेल.|यह बदलाव सिर्फ़ आपके लिए है, और हर फोन या कंप्यूटर पर दिखेगा जहाँ आप लॉगिन करें.
Th.Ready|Ready themes|तयार थीम|तैयार थीम
Th.Colours|Your own colours|तुमचे स्वतःचे रंग|आपके अपने रंग
Th.Primary|Buttons and links|बटणं आणि लिंक|बटन और लिंक
Th.Side1|Menu, top colour|मेनूचा वरचा रंग|मेनू का ऊपरी रंग
Th.Side2|Menu, bottom colour|मेनूचा खालचा रंग|मेनू का निचला रंग
Th.Background|Page background|पानाची पार्श्वभूमी|पृष्ठ की पृष्ठभूमि
Th.Card|Box background|चौकटीचा रंग|बॉक्स का रंग
Th.Text|Writing|अक्षरांचा रंग|अक्षरों का रंग
Th.LowContrast|The writing may be hard to read with these colours.|या रंगांवर अक्षरं वाचायला अवघड जाऊ शकतात.|इन रंगों पर अक्षर पढ़ना कठिन हो सकता है.
Th.Shape|Writing and layout|अक्षरं आणि रचना|अक्षर और बनावट
Th.Font|Font|अक्षरांचा प्रकार|फ़ॉन्ट
Th.Size|Size|आकार|आकार
Th.Radius|Rounded corners|कोपऱ्यांचा गोलपणा|कोनों की गोलाई
Th.Density|Spacing|अंतर|दूरी
Th.Menu|Menu side|मेनू कोणत्या बाजूला|मेनू किस तरफ़
Th.Left|Left|डावीकडे|बाईं ओर
Th.Right|Right|उजवीकडे|दाईं ओर
Th.MotionOff|Turn off animations|ॲनिमेशन बंद करा|एनिमेशन बंद करें
Th.Reset|Back to the original theme|मूळ थीम परत आणा|मूल थीम वापस लाएँ
Th.P.Green|Green|हिरवा|हरा
Th.P.Blue|Blue|निळा|नीला
Th.P.Saffron|Saffron|केशरी|केसरिया
Th.P.Purple|Purple|जांभळा|बैंगनी
Th.P.Pink|Pink|गुलाबी|गुलाबी
Th.P.Soil|Soil|मातीचा|मिट्टी
Th.P.Night|Night|रात्र|रात
Th.P.Black|Black|काळा|काला
Th.F.default|Standard|नेहमीचा|सामान्य
Th.F.system|Device font|फोनचा फॉन्ट|डिवाइस फ़ॉन्ट
Th.F.serif|Book style|पुस्तकासारखा|किताब जैसा
Th.F.rounded|Rounded|गोलसर|गोल
Th.D.compact|Tight|कमी|कम
Th.D.normal|Normal|मध्यम|मध्यम
Th.D.spacious|Roomy|जास्त|ज़्यादा
Auth.Welcome|Welcome back|पुन्हा स्वागत आहे|फिर से स्वागत है
Auth.WelcomeSub|Sign in to your account|तुमच्या खात्यात लॉगिन करा|अपने खाते में लॉगिन करें
Auth.NewHere|New here?|नवीन आहात?|नए हैं?
Auth.ShowPassword|Show password|पासवर्ड दाखवा|पासवर्ड दिखाएँ
Auth.HeroTitle|Your whole farm's accounts in one place|शेतीचा संपूर्ण हिशोब एकाच ठिकाणी|खेती का पूरा हिसाब एक जगह
Auth.Hero1|Crops, spraying and expenses|पिके, फवारणी आणि खर्च|फ़सल, छिड़काव और खर्च
Auth.Hero2|Udhari vahi and money matters|उधारी वही आणि पैशांचा हिशोब|उधार बही और पैसों का हिसाब
Auth.Hero3|Veterinary doctors and their bills|पशुवैद्य डॉक्टर आणि त्यांची बिले|पशु चिकित्सक और उनके बिल
Auth.Hero4|Reminders on your phone|फोनवर आठवणी|फोन पर रिमाइंडर
Ch.Other|Other|इतर|अन्य
Ch.Table|Show figures|आकडे पाहा|आँकड़े देखें
Ch.PaidDue|Paid and still to pay|दिलेले आणि बाकी|दिया और बाकी
Ch.Paid|Paid|दिलेले|दिया
Ch.Due|Pending|बाकी|बाकी
Ch.Collection|Bill money: received and due|बिलाचे पैसे: जमा आणि बाकी|बिल का पैसा: जमा और बाकी
Ch.Diseases|Illnesses treated (6 months)|उपचार केलेले आजार (6 महिने)|इलाज की गई बीमारियाँ (6 महीने)
Ch.Trend|Last 6 months|मागील 6 महिने|पिछले 6 महीने
Ch.CropExpense|Expense by crop|पिकानुसार खर्च|फ़सल अनुसार खर्च
Ch.CropIncome|Income by crop|पिकानुसार उत्पन्न|फ़सल अनुसार आय
Ch.ByDoctor|Bills by doctor|डॉक्टरनुसार बिल|डॉक्टर अनुसार बिल
Ch.UsersByType|Accounts by type|प्रकारानुसार खाती|प्रकार अनुसार खाते
Ch.Joined|New accounts, last 6 months|नवीन खाती, मागील 6 महिने|नए खाते, पिछले 6 महीने
Th.Secondary|Highlight colour|उठाव रंग|उभार रंग
Th.Accent|Accent colour|विशेष रंग|विशेष रंग
Th.P.Emerald|Emerald|पाचू हिरवा|पन्ना हरा
Th.P.Midnight|Midnight|मध्यरात्र|आधी रात
Th.P.Earth|Organic Earth|काळी माती|जैविक मिट्टी
Th.P.Mint|Mint Minimal|पुदिना|पुदीना
Th.P.Royal|Royal Green|राजेशाही हिरवा|शाही हरा
Ui.Skip|Skip to content|मुख्य मजकुरावर जा|मुख्य सामग्री पर जाएँ
Ui.Menu|Menu|मेनू|मेनू
Ui.More|More|आणखी|और
Ui.Close|Close|बंद करा|बंद करें
name@example.com|name@example.com|नाव@example.com|नाम@example.com
Audit log|Audit log|कामकाज नोंद|गतिविधि लॉग
Entity|Entity|नोंद प्रकार|रिकॉर्ड प्रकार
Action|Action|कृती|क्रिया
User|User|वापरकर्ता|उपयोगकर्ता
Coupons|Coupons|कूपन|कूपन
CODE|CODE|कोड|कोड
% off|% off|% सूट|% छूट
Max uses|Max uses|कमाल वापर|अधिकतम उपयोग
Valid days|Valid days|वैध दिवस|वैध दिन
Create|Create|तयार करा|बनाएँ
Used|Used|वापरले|उपयोग हुआ
Active|Active|सुरू|सक्रिय
Disabled|Disabled|बंद|बंद
Moderation|Moderation|तपासणी|निगरानी
Reported / hidden posts|Reported / hidden posts|तक्रार केलेल्या / लपवलेल्या पोस्ट|रिपोर्ट की गई / छिपी पोस्ट
Nothing to review|Nothing to review|तपासण्यासारखे काही नाही|जाँचने के लिए कुछ नहीं
Restore|Restore|परत आणा|वापस लाएँ
Hide|Hide|लपवा|छिपाएँ
Delete|Delete|काढून टाका|हटाएँ
Order disputes|Order disputes|ऑर्डर तक्रारी|ऑर्डर विवाद
No disputes|No disputes|तक्रार नाही|कोई विवाद नहीं
Active produce listings|Active produce listings|सुरू असलेल्या शेतमाल जाहिराती|सक्रिय उपज विज्ञापन
Close|Close|बंद करा|बंद करें
← Roles|← Roles|← भूमिका|← भूमिकाएँ
Changes apply after the affected users sign in again (their sessions are invalidated on save).|Changes apply after the affected users sign in again (their sessions are invalidated on save).|बदल संबंधित वापरकर्ते पुन्हा लॉगिन केल्यावर लागू होतात.|बदलाव संबंधित उपयोगकर्ताओं के दोबारा लॉगिन करने पर लागू होंगे.
Module|Module|विभाग|मॉड्यूल
Subscription plans|Subscription plans|सदस्यता प्लॅन|सदस्यता प्लान
AI:|AI:|एआय:|एआई:
Plan editing, limits enforcement and Razorpay checkout are not built yet.|Plan editing, limits enforcement and Razorpay checkout are not built yet.|प्लॅन बदलणे, मर्यादा लागू करणे आणि रेझरपे पेमेंट अजून तयार झालेले नाही.|प्लान बदलना, सीमा लागू करना और रेज़रपे भुगतान अभी नहीं बना है.
Roles|Roles|भूमिका|भूमिकाएँ
Role|Role|भूमिका|भूमिका
EN / MR / HI|EN / MR / HI|इंग्रजी / मराठी / हिंदी|अंग्रेज़ी / मराठी / हिंदी
system|system|प्रणाली|सिस्टम
Permissions|Permissions|परवानग्या|अनुमतियाँ
New custom role name|New custom role name|नवीन भूमिकेचे नाव|नई भूमिका का नाम
AI & integrations|AI & integrations|एआय आणि जोडण्या|एआई और एकीकरण
Read-only status. Keys are supplied through environment variables / secret storage and are never shown or stored in the database.|Read-only status. Keys are supplied through environment variables / secret storage and are never shown or stored in the database.|फक्त पाहण्यासाठी स्थिती. गुप्त की सर्व्हरच्या सेटिंगमधून येतात; त्या कधीही दाखवल्या किंवा डेटाबेसमध्ये साठवल्या जात नाहीत.|केवल देखने के लिए स्थिति. गुप्त कुंजियाँ सर्वर सेटिंग से आती हैं; वे न दिखाई जाती हैं, न डेटाबेस में रखी जाती हैं.
Support tickets|Support tickets|मदत विनंत्या|सहायता अनुरोध
No tickets|No tickets|विनंती नाही|कोई अनुरोध नहीं
Reply|Reply|उत्तर|जवाब
Users|Users|वापरकर्ते|उपयोगकर्ता
Locked|Locked|बंद केलेले|लॉक
Unlock|Unlock|सुरू करा|अनलॉक करें
Lock|Lock|बंद करा|लॉक करें
Shops|Shops|दुकाने|दुकानें
Shop|Shop|दुकान|दुकान
Licence|Licence|परवाना|लाइसेंस
District|District|जिल्हा|ज़िला
Revoke|Revoke|रद्द करा|रद्द करें
Approve|Approve|मंजूर करा|मंज़ूर करें
Experts|Experts|तज्ज्ञ|विशेषज्ञ
Expert|Expert|तज्ज्ञ|विशेषज्ञ
Qualification|Qualification|शिक्षण|योग्यता
Image analysis needs an AI provider with vision support, which is not configured on this server. You can still ask an expert.|Image analysis needs an AI provider with vision support, which is not configured on this server. You can still ask an expert.|फोटो तपासणीसाठी लागणारी एआय सेवा या सर्व्हरवर जोडलेली नाही. तुम्ही तज्ज्ञाला विचारू शकता.|फोटो जाँच के लिए ज़रूरी एआई सेवा इस सर्वर पर जुड़ी नहीं है. आप विशेषज्ञ से पूछ सकते हैं.
Monthly AI limit reached.|Monthly AI limit reached.|या महिन्याची एआय मर्यादा संपली.|इस महीने की एआई सीमा पूरी हो गई.
Upgrade|Upgrade|प्लॅन वाढवा|प्लान बढ़ाएँ
Monthly AI limit reached for your plan. Questions about your own records still work.|Monthly AI limit reached for your plan. Questions about your own records still work.|तुमच्या प्लॅनची या महिन्याची एआय मर्यादा संपली. तुमच्या नोंदींबद्दलचे प्रश्न अजूनही विचारता येतात.|आपके प्लान की इस महीने की एआई सीमा पूरी हो गई. अपने रिकॉर्ड के सवाल अब भी पूछ सकते हैं.
AI is not configured on this server, so only questions about your records can be answered (e.g. "last month expense on pomegranate", "most profitable crop").|AI is not configured on this server, so only questions about your records can be answered (e.g. "last month expense on pomegranate", "most profitable crop").|या सर्व्हरवर एआय जोडलेले नाही, म्हणून फक्त तुमच्या नोंदींबद्दलच्या प्रश्नांची उत्तरे मिळतील (उदा. "मागील महिन्यात डाळिंबावर खर्च", "सर्वात नफ्याचे पीक").|इस सर्वर पर एआई जुड़ा नहीं है, इसलिए केवल आपके रिकॉर्ड के सवालों के जवाब मिलेंगे (जैसे "पिछले महीने अनार पर खर्च", "सबसे लाभदायक फ़सल").
Please type a question.|Please type a question.|कृपया प्रश्न लिहा.|कृपया सवाल लिखें.
Source:|Source:|स्रोत:|स्रोत:
Could not understand. Try e.g. "2 एकर डाळिंबाला 2500 रुपयांची फवारणी".|Could not understand. Try e.g. "2 एकर डाळिंबाला 2500 रुपयांची फवारणी".|समजले नाही. असे सांगून पाहा: "2 एकर डाळिंबाला 2500 रुपयांची फवारणी".|समझ नहीं आया. ऐसे कहकर देखें: "2 एकड़ अनार पर 2500 रुपये का छिड़काव".
Detected area:|Detected area:|ओळखलेले क्षेत्र:|पहचाना गया क्षेत्र:
PDF|PDF|पीडीएफ|पीडीएफ
Equipment|Equipment|अवजारे|उपकरण
Type|Type|प्रकार|प्रकार
Service area|Service area|सेवा क्षेत्र|सेवा क्षेत्र
₹ / hour|₹ / hour|₹ / तास|₹ / घंटा
₹ / day|₹ / day|₹ / दिवस|₹ / दिन
Regulated service|Regulated service|नियमन असलेली सेवा|विनियमित सेवा
Start|Start|सुरुवात|शुरू
End|End|शेवट|समाप्ति
Work location / address|Work location / address|कामाचे ठिकाण / पत्ता|काम का स्थान / पता
My bookings|My bookings|माझी बुकिंग|मेरी बुकिंग
When|When|केव्हा|कब
Cancel|Cancel|रद्द करा|रद्द करें
My equipment|My equipment|माझी अवजारे|मेरे उपकरण
All types|All types|सर्व प्रकार|सभी प्रकार
Regulated service (e.g. agricultural drone): provider and operator must hold the permissions required by law. Confirm before booking.|Regulated service (e.g. agricultural drone): provider and operator must hold the permissions required by law. Confirm before booking.|नियमन असलेली सेवा (उदा. शेती ड्रोन): सेवा देणारा आणि चालवणारा यांच्याकडे कायद्यानुसार परवानगी हवी. बुकिंगपूर्वी खात्री करा.|विनियमित सेवा (जैसे कृषि ड्रोन): सेवा देने वाले और चलाने वाले के पास कानूनी अनुमति होनी चाहिए. बुकिंग से पहले पुष्टि करें.
Booked:|Booked:|बुक झालेले:|बुक:
Book|Book|बुक करा|बुक करें
₹/hr|₹/hr|₹/तास|₹/घंटा
₹/day|₹/day|₹/दिवस|₹/दिन
/hr|/hr|/तास|/घंटा
/day|/day|/दिवस|/दिन
Booking requests|Booking requests|बुकिंग विनंत्या|बुकिंग अनुरोध
Customer|Customer|ग्राहक|ग्राहक
Done|Done|पूर्ण|पूरा
Fee ₹|Fee ₹|शुल्क ₹|शुल्क ₹
Online payment is not integrated; settle with the expert directly.|Online payment is not integrated; settle with the expert directly.|ऑनलाइन पेमेंट जोडलेले नाही; तज्ज्ञाशी थेट व्यवहार करा.|ऑनलाइन भुगतान जुड़ा नहीं है; विशेषज्ञ से सीधे लेन-देन करें.
Share a summary of my farm finances and crops with this expert (I consent)|Share a summary of my farm finances and crops with this expert (I consent)|माझ्या शेतीचा खर्च-उत्पन्न आणि पिकांचा सारांश या तज्ज्ञाला दाखवा (माझी संमती आहे)|मेरी खेती के खर्च-आय और फ़सलों का सार इस विशेषज्ञ को दिखाएँ (मेरी सहमति है)
Consultations|Consultations|सल्लामसलत|परामर्श
My profile|My profile|माझी प्रोफाईल|मेरी प्रोफ़ाइल
Advice from experts is their own professional opinion. AI suggestions in this app are not expert advice.|Advice from experts is their own professional opinion. AI suggestions in this app are not expert advice.|तज्ज्ञांचा सल्ला हे त्यांचे स्वतःचे व्यावसायिक मत आहे. या ॲपमधील एआय सूचना म्हणजे तज्ज्ञ सल्ला नाही.|विशेषज्ञ की सलाह उनकी अपनी पेशेवर राय है. इस ऐप के एआई सुझाव विशेषज्ञ सलाह नहीं हैं.
Name, crop, district|Name, crop, district|नाव, पीक, जिल्हा|नाम, फ़सल, ज़िला
verified|verified|तपासलेले|सत्यापित
Expert profile|Expert profile|तज्ज्ञ प्रोफाईल|विशेषज्ञ प्रोफ़ाइल
Not verified yet. An administrator checks your qualification before you appear in the directory.|Not verified yet. An administrator checks your qualification before you appear in the directory.|अजून तपासणी झालेली नाही. यादीत दिसण्यापूर्वी प्रशासक तुमचे शिक्षण तपासतो.|अभी सत्यापन नहीं हुआ. सूची में दिखने से पहले प्रशासक आपकी योग्यता जाँचता है.
Specialization|Specialization|विशेष विषय|विशेषज्ञता
About|About|माहिती|परिचय
Farm summary shared with consent|Farm summary shared with consent|संमतीने दाखवलेला शेती सारांश|सहमति से साझा खेती सार
Expenses ₹|Expenses ₹|खर्च ₹|खर्च ₹
Review|Review|अभिप्राय|समीक्षा
Other|Other|इतर|अन्य
kg/|kg/|किलो/|किलो/
kg|kg|किलो|किलो
/kg|/kg|/किलो|/किलो
₹/kg|₹/kg|₹/किलो|₹/किलो
Manufacturer|Manufacturer|उत्पादक कंपनी|निर्माता
Active ingredient|Active ingredient|सक्रिय घटक|सक्रिय तत्व
Paid in full|Paid in full|पूर्ण पैसे दिले|पूरा भुगतान
WhatsApp|WhatsApp|व्हॉट्सॲप|व्हाट्सऐप
SMS|SMS|एसएमएस|एसएमएस
Permanent|Permanent|कायमस्वरूपी|स्थायी
Balance|Balance|बाकी|बाकी
Commodity e.g. Onion|Commodity e.g. Onion|शेतमाल उदा. कांदा|उपज जैसे प्याज़
State|State|राज्य|राज्य
Price service is temporarily unavailable.|Price service is temporarily unavailable.|भाव सेवा तात्पुरती बंद आहे.|भाव सेवा अस्थायी रूप से बंद है.
Market|Market|बाजार|बाज़ार
Min|Min|किमान|न्यूनतम
Max|Max|कमाल|अधिकतम
Modal|Modal|सर्वसाधारण|सामान्य
Delivery options|Delivery options|पोहोच पर्याय|डिलीवरी विकल्प
Your phone number is shared with a buyer only after you accept their offer.|Your phone number is shared with a buyer only after you accept their offer.|तुम्ही ऑफर स्वीकारल्यावरच तुमचा फोन नंबर खरेदीदाराला दिसतो.|आपके ऑफ़र स्वीकार करने पर ही आपका फ़ोन नंबर खरीदार को दिखता है.
Orders|Orders|ऑर्डर|ऑर्डर
Offers|Offers|ऑफर|ऑफ़र
My listings|My listings|माझ्या जाहिराती|मेरे विज्ञापन
Make offer|Make offer|ऑफर द्या|ऑफ़र दें
Received|Received|आलेले|प्राप्त
Buyer|Buyer|खरेदीदार|खरीदार
Sent|Sent|पाठवलेले|भेजे गए
Withdraw|Withdraw|मागे घ्या|वापस लें
· paid ₹|· paid ₹|· दिलेले ₹|· दिया ₹
Dispute:|Dispute:|तक्रार:|विवाद:
Dispatched|Dispatched|पाठवले|रवाना
Dispute reason|Dispute reason|तक्रारीचे कारण|विवाद का कारण
₹ paid|₹ paid|₹ दिले|₹ दिया
paid|paid|दिले|दिया
Packaging|Packaging|पॅकिंग|पैकिंग
mic|mic|माइक|माइक
My shop|My shop|माझे दुकान|मेरी दुकान
ℹ Online seller prices:|ℹ Online seller prices:|ℹ ऑनलाइन विक्रेत्यांचे भाव:|ℹ ऑनलाइन विक्रेताओं के भाव:
Only prices entered by verified shops are shown.|Only prices entered by verified shops are shown.|फक्त तपासलेल्या दुकानांनी भरलेले भाव दाखवले आहेत.|केवल सत्यापित दुकानों के भरे भाव दिखाए गए हैं.
Product, manufacturer, active ingredient, category|Product, manufacturer, active ingredient, category|वस्तू, कंपनी, सक्रिय घटक, प्रकार|उत्पाद, निर्माता, सक्रिय तत्व, श्रेणी
Product|Product|वस्तू|उत्पाद
Pack|Pack|पॅक|पैक
MRP|MRP|छापील किंमत|अधिकतम खुदरा मूल्य
Price|Price|भाव|भाव
Per g/ml|Per g/ml|प्रति ग्रॅम/मिली|प्रति ग्राम/मिली
Delivery|Delivery|पोहोच|डिलीवरी
Total|Total|एकूण|कुल
You save|You save|तुमची बचत|आपकी बचत
regulated|regulated|नियमन असलेले|विनियमित
price history|price history|भावाचा इतिहास|भाव इतिहास
Order|Order|ऑर्डर करा|ऑर्डर करें
out of stock|out of stock|साठा संपला|स्टॉक खत्म
Shop profile|Shop profile|दुकान प्रोफाईल|दुकान प्रोफ़ाइल
Create your shop profile first.|Create your shop profile first.|आधी दुकानाची प्रोफाईल तयार करा.|पहले दुकान की प्रोफ़ाइल बनाएँ.
Your shop is awaiting verification by an administrator. It is not listed in price comparison until verified.|Your shop is awaiting verification by an administrator. It is not listed in price comparison until verified.|तुमच्या दुकानाची प्रशासकाकडून तपासणी बाकी आहे. तोपर्यंत ते भाव तुलनेत दिसणार नाही.|आपकी दुकान का सत्यापन बाकी है. तब तक वह भाव तुलना में नहीं दिखेगी.
Stock|Stock|साठा|स्टॉक
in stock|in stock|साठ्यात आहे|उपलब्ध
Qty|Qty|नग|मात्रा
Shop orders|Shop orders|दुकान ऑर्डर|दुकान ऑर्डर
Formulation|Formulation|स्वरूप|स्वरूप
Pack size|Pack size|पॅक आकार|पैक आकार
Unit|Unit|एकक|इकाई
ml|ml|मिली|मिली
MRP ₹|MRP ₹|छापील किंमत ₹|अधिकतम खुदरा मूल्य ₹
Price ₹|Price ₹|भाव ₹|भाव ₹
Delivery ₹|Delivery ₹|पोहोच खर्च ₹|डिलीवरी खर्च ₹
The licence number is checked by an administrator. Changing it removes verification until re-approved.|The licence number is checked by an administrator. Changing it removes verification until re-approved.|परवाना क्रमांक प्रशासक तपासतो. तो बदलल्यास पुन्हा मंजुरी मिळेपर्यंत तपासणी रद्द होते.|लाइसेंस नंबर प्रशासक जाँचता है. बदलने पर दोबारा मंज़ूरी तक सत्यापन हट जाता है.
Licence number|Licence number|परवाना क्रमांक|लाइसेंस नंबर
Home delivery|Home delivery|घरपोच|होम डिलीवरी
Pickup|Pickup|स्वतः घेऊन जाणे|खुद ले जाना
Razorpay|Razorpay|रेझरपे|रेज़रपे
test mode|test mode|चाचणी मोड|परीक्षण मोड
: no real money is charged.|: no real money is charged.|: खरे पैसे कापले जात नाहीत.|: असली पैसे नहीं कटते.
Dev: activate without payment|Dev: activate without payment|चाचणी: पेमेंटशिवाय सुरू करा|परीक्षण: बिना भुगतान चालू करें
Test mode — use Razorpay's published test cards. No real money is charged.|Test mode — use Razorpay's published test cards. No real money is charged.|चाचणी मोड — रेझरपेची चाचणी कार्डे वापरा. खरे पैसे कापले जात नाहीत.|परीक्षण मोड — रेज़रपे के परीक्षण कार्ड इस्तेमाल करें. असली पैसे नहीं कटते.
Pay securely|Pay securely|सुरक्षित पेमेंट करा|सुरक्षित भुगतान करें
B.V.Sc. & A.H.|B.V.Sc. & A.H.|बी.व्ही.एस्सी. आणि ए.एच.|बी.वी.एससी. और ए.एच.
Support reply|Support reply|मदत विभागाचे उत्तर|सहायता का जवाब
Your ticket was updated.|Your ticket was updated.|तुमच्या विनंतीवर उत्तर आले आहे.|आपके अनुरोध पर जवाब आया है.
Choose a photo up to 5 MB.|Choose a photo up to 5 MB.|5 एमबी पर्यंतचा फोटो निवडा.|5 एमबी तक का फोटो चुनें.
Only JPEG, PNG or WebP photos are accepted.|Only JPEG, PNG or WebP photos are accepted.|फक्त फोटो फाईल (जेपीजी, पीएनजी, वेबपी) चालते.|केवल फोटो फ़ाइल (जेपीजी, पीएनजी, वेबपी) चलती है.
Paid > Amount|Paid > Amount|दिलेली रक्कम एकूण रकमेपेक्षा जास्त आहे|दी गई राशि कुल राशि से ज़्यादा है
Damaged + wastage exceeds harvest|Damaged + wastage exceeds harvest|खराब आणि वाया गेलेला माल काढणीपेक्षा जास्त आहे|खराब और बर्बाद माल उपज से ज़्यादा है
Enter a valid phone number and a message up to 480 characters.|Enter a valid phone number and a message up to 480 characters.|योग्य फोन नंबर आणि 480 अक्षरांपर्यंत संदेश लिहा.|सही फ़ोन नंबर और 480 अक्षरों तक संदेश लिखें.
Daily SMS limit reached.|Daily SMS limit reached.|आजची एसएमएस मर्यादा संपली.|आज की एसएमएस सीमा पूरी हो गई.
Please confirm SMS consent first.|Please confirm SMS consent first.|आधी एसएमएस संमती द्या.|पहले एसएमएस सहमति दें.
Enter a commodity and a valid price.|Enter a commodity and a valid price.|शेतमाल आणि योग्य भाव भरा.|उपज और सही भाव भरें.
Quantity exceeds what is available|Quantity exceeds what is available|उपलब्ध साठ्यापेक्षा जास्त प्रमाण आहे|मात्रा उपलब्ध स्टॉक से ज़्यादा है
End date must be after start date|End date must be after start date|शेवटची तारीख सुरुवातीनंतरची हवी|अंतिम तारीख शुरू के बाद की होनी चाहिए
Choose a file.|Choose a file.|फाईल निवडा.|फ़ाइल चुनें.
File is larger than 5 MB.|File is larger than 5 MB.|फाईल 5 एमबी पेक्षा मोठी आहे.|फ़ाइल 5 एमबी से बड़ी है.
Only PDF, JPG, PNG or WebP files are allowed.|Only PDF, JPG, PNG or WebP files are allowed.|फक्त पीडीएफ किंवा फोटो फाईल चालते.|केवल पीडीएफ या फोटो फ़ाइल चलती है.
File content does not match its type.|File content does not match its type.|फाईल तिच्या प्रकाराशी जुळत नाही.|फ़ाइल अपने प्रकार से मेल नहीं खाती.
Storage quota exceeded. Delete files or upgrade.|Storage quota exceeded. Delete files or upgrade.|साठवण मर्यादा संपली. फाईल्स काढा किंवा प्लॅन वाढवा.|स्टोरेज सीमा पूरी हो गई. फ़ाइलें हटाएँ या प्लान बढ़ाएँ.
Password is incorrect.|Password is incorrect.|पासवर्ड चुकीचा आहे.|पासवर्ड गलत है.
The platform administrator account cannot be deleted here.|The platform administrator account cannot be deleted here.|मुख्य प्रशासक खाते येथून काढता येत नाही.|मुख्य प्रशासक खाता यहाँ से नहीं हटाया जा सकता.
Code already exists.|Code already exists.|हा कोड आधीच आहे.|यह कोड पहले से है.
Enter an hourly or daily rate|Enter an hourly or daily rate|तासाचा किंवा दिवसाचा दर भरा|प्रति घंटा या प्रति दिन दर भरें
You cannot book your own equipment|You cannot book your own equipment|स्वतःचे अवजार बुक करता येत नाही|अपना उपकरण बुक नहीं कर सकते
End must be after start|End must be after start|शेवटची वेळ सुरुवातीनंतरची हवी|समाप्ति शुरू के बाद होनी चाहिए
Start must be in the future|Start must be in the future|सुरुवातीची वेळ पुढची हवी|शुरू का समय आगे का होना चाहिए
Already booked for that time|Already booked for that time|त्या वेळेसाठी आधीच बुकिंग आहे|उस समय के लिए पहले से बुकिंग है
Create your shop profile first|Create your shop profile first|आधी दुकानाची प्रोफाईल तयार करा|पहले दुकान की प्रोफ़ाइल बनाएँ
Price cannot exceed MRP|Price cannot exceed MRP|भाव छापील किमतीपेक्षा जास्त असू शकत नाही|भाव अधिकतम खुदरा मूल्य से ज़्यादा नहीं हो सकता
Online payment is not configured on this server.|Online payment is not configured on this server.|या सर्व्हरवर ऑनलाइन पेमेंट जोडलेले नाही.|इस सर्वर पर ऑनलाइन भुगतान जुड़ा नहीं है.
Could not start the payment. Please try again.|Could not start the payment. Please try again.|पेमेंट सुरू करता आले नाही. पुन्हा प्रयत्न करा.|भुगतान शुरू नहीं हो सका. दोबारा कोशिश करें.
Payment verified. Plan activated.|Payment verified. Plan activated.|पेमेंट तपासले. प्लॅन सुरू झाला.|भुगतान सत्यापित. प्लान चालू हुआ.
Offline|Offline|इंटरनेट नाही|इंटरनेट नहीं
entries waiting to sync|entries waiting to sync|नोंदी पाठवायच्या बाकी|प्रविष्टियाँ भेजनी बाकी
Saved offline — will sync automatically|Saved offline — will sync automatically|ऑफलाइन जतन केले — नेट आल्यावर आपोआप पाठवले जाईल|ऑफ़लाइन सहेजा — नेट आने पर अपने-आप भेजा जाएगा
Offline — online-only features unavailable|Offline — online-only features unavailable|इंटरनेट नाही — काही सुविधा बंद आहेत|इंटरनेट नहीं — कुछ सुविधाएँ बंद हैं
Added|Added|जोडले|जोड़ा
Modified|Modified|बदलले|बदला
Deleted|Deleted|काढले|हटाया
Enum.Added|Added|जोडले|जोड़ा
Enum.Modified|Modified|बदलले|बदला
Enum.Deleted|Deleted|काढले|हटाया
Enum.Plants|Plants|रोपे|पौधे
Enum.Customer|Customer|ग्राहक|ग्राहक
Enum.Supplier|Supplier|पुरवठादार|आपूर्तिकर्ता
Enum.Worker|Worker|कामगार|मज़दूर
Enum.Doctor|Doctor|डॉक्टर|डॉक्टर
Enum.Daily|Daily|रोजंदारी|दैनिक
Enum.Hourly|Hourly|तासावर|प्रति घंटा
Enum.PieceRate|Piece rate|कामावर (उक्ते)|ठेके पर
Enum.Monthly|Monthly|मासिक|मासिक
Enum.Seed|Seed|बियाणे|बीज
Enum.SparePart|Spare part|सुटे भाग|पुर्ज़े
Enum.Equipment|Equipment|अवजारे|उपकरण
Enum.Inward|Inward|आवक|आवक
Enum.Outward|Outward|जावक|जावक
Enum.Adjustment|Adjustment|दुरुस्ती|समायोजन
Enum.TransferIn|Transfer in|इकडे आणले|अंदर लाया
Enum.TransferOut|Transfer out|बाहेर पाठवले|बाहर भेजा
Enum.PurchaseReturn|Purchase return|खरेदी परत|खरीद वापसी
Enum.Consumption|Consumption|वापर|खपत
Enum.Manual|Manual|स्वतः नोंद|हाथ से
Enum.Spray|Spray|फवारणी|छिड़काव
Enum.Purchase|Purchase|खरेदी|खरीद
Enum.Harvest|Harvest|काढणी|कटाई
Enum.Sale|Sale|विक्री|बिक्री
Enum.Pending|Pending|प्रलंबित|लंबित
Enum.Confirmed|Confirmed|निश्चित|पुष्टि हुई
Enum.Dispatched|Dispatched|पाठवले|रवाना
Enum.Delivered|Delivered|पोहोचले|पहुँचाया
Enum.Cancelled|Cancelled|रद्द|रद्द
Enum.Disputed|Disputed|तक्रार आहे|विवादित
Enum.Requested|Requested|विनंती केली|अनुरोध किया
Enum.ComposerOpened|Composer opened|संदेश खिडकी उघडली|संदेश विंडो खुली
Enum.UserReportedSent|User reported sent|पाठवल्याचे तुम्ही कळवले|आपने भेजा बताया
Enum.ProviderQueued|Provider queued|सेवेकडे रांगेत|सेवा की कतार में
Enum.ProviderDelivered|Provider delivered|पोहोचला|पहुँच गया
Enum.Failed|Failed|अयशस्वी|विफल
Enum.Trial|Trial|चाचणी|परीक्षण
Enum.Active|Active|सुरू|सक्रिय
Enum.GracePeriod|Grace period|वाढीव मुदत|अतिरिक्त अवधि
Enum.Expired|Expired|मुदत संपली|समाप्त
Enum.Farmer|Farmer|शेतकरी|किसान
Enum.Shop|Shop|दुकान|दुकान
Enum.Expert|Expert|तज्ज्ञ|विशेषज्ञ
Enum.EquipmentProvider|Equipment provider|अवजार सेवा|उपकरण सेवा
Enum.Admin|Admin|प्रशासक|प्रशासक
Enum.Vet|Vet|पशुवैद्य|पशु चिकित्सक
Enum.Soil|Soil|माती|मिट्टी
Enum.Water|Water|पाणी|पानी
Enum.Open|Open|खुली|खुला
Enum.InProgress|In progress|काम सुरू|जारी
Enum.Resolved|Resolved|सोडवले|हल हुआ
Enum.Closed|Closed|बंद|बंद
Enum.Sold|Sold|विकले|बिक गया
Enum.Accepted|Accepted|स्वीकारले|स्वीकृत
Enum.Rejected|Rejected|नाकारले|अस्वीकृत
Enum.Withdrawn|Withdrawn|मागे घेतले|वापस लिया
Enum.Tractor|Tractor|ट्रॅक्टर|ट्रैक्टर
Enum.Rotavator|Rotavator|रोटाव्हेटर|रोटावेटर
Enum.Cultivator|Cultivator|कल्टिव्हेटर|कल्टीवेटर
Enum.Harvester|Harvester|हार्वेस्टर|हार्वेस्टर
Enum.Sprayer|Sprayer|फवारणी यंत्र|स्प्रेयर
Enum.Drone|Drone|ड्रोन|ड्रोन
Enum.WaterTanker|Water tanker|पाण्याचा टँकर|पानी का टैंकर
Enum.Completed|Completed|पूर्ण|पूरा
Enum.Answered|Answered|उत्तर दिले|जवाब दिया
Enum.Created|Created|तयार|बना
Enum.Paid|Paid|पैसे दिले|भुगतान हुआ
Enum.Refunded|Refunded|परत दिले|वापस किया
Enum.Done|Done|पूर्ण|पूरा
Enum.Waiting|Waiting|प्रतीक्षा|प्रतीक्षा
Enum.Pregnant|Pregnant|गाभण|गाभिन
Enum.NotPregnant|Not pregnant|गाभण नाही|गाभिन नहीं
Enum.Calved|Calved|व्यायली|ब्याई
Enum.kg|kg|किलो|किलो
Enum.L|L|लिटर|लीटर
Enum.ml|ml|मिली|मिली
Enum.g|g|ग्रॅम|ग्राम
Asked by me|Asked by me|मी विचारलेले|मेरे पूछे हुए
Buying|Buying|खरेदी|खरीद
Selling|Selling|विक्री|बिक्री
The provider must confirm. Payment is settled directly with the provider; online payment is not integrated.|The provider must confirm. Payment is settled directly with the provider; online payment is not integrated.|सेवा देणाऱ्याची मंजुरी लागेल. पैसे त्यांना थेट द्या; ऑनलाइन पेमेंट जोडलेले नाही.|सेवा देने वाले की मंज़ूरी ज़रूरी है. पैसे उन्हें सीधे दें; ऑनलाइन भुगतान जुड़ा नहीं है.
Excel (CSV)|Excel (CSV)|एक्सेल (सीएसव्ही)|एक्सेल (सीएसवी)
free forever|free forever|कायम मोफत|हमेशा मुफ़्त
farms|farms|शेत|खेत
plots|plots|प्लॉट|प्लॉट
month|month|महिना|महीना
MB storage|MB storage|एमबी साठवण|एमबी स्टोरेज
When (UTC)|When (UTC)|वेळ (यूटीसी)|समय (यूटीसी)
configured|configured|जोडलेले|जुड़ा हुआ
not configured|not configured|जोडलेले नाही|जुड़ा नहीं
Razorpay payments|Razorpay payments|रेझरपे पेमेंट|रेज़रपे भुगतान
AI providers|AI providers|एआय सेवा|एआई सेवाएँ
Mandi prices (data.gov.in)|Mandi prices (data.gov.in)|बाजार समिती भाव (सरकारी माहिती)|मंडी भाव (सरकारी डेटा)
Weather (Open-Meteo)|Weather (Open-Meteo)|हवामान सेवा|मौसम सेवा
Server-side SMS gateway|Server-side SMS gateway|सर्व्हरवरून एसएमएस|सर्वर से एसएमएस
WhatsApp / push notifications|WhatsApp / push notifications|व्हॉट्सॲप / फोन सूचना|व्हाट्सऐप / फ़ोन सूचनाएँ
Database|Database|डेटाबेस|डेटाबेस
no key needed|no key needed|की लागत नाही|कुंजी नहीं चाहिए
key present|key present|की जोडली आहे|कुंजी मौजूद है
not implemented|not implemented|अजून तयार नाही|अभी नहीं बना
not integrated — the SMS composer opens the user's own phone app|not integrated — the SMS composer opens the user's own phone app|जोडलेले नाही — एसएमएस तुमच्या फोनच्या ॲपमध्ये उघडतो|जुड़ा नहीं — एसएमएस आपके फ़ोन के ऐप में खुलता है
set Ai:Providers (Gemini, OpenAI-compatible or local Ollama)|set Ai:Providers (Gemini, OpenAI-compatible or local Ollama)|सर्व्हर सेटिंगमध्ये एआय सेवा भरा|सर्वर सेटिंग में एआई सेवा भरें
set MarketData:ApiKey|set MarketData:ApiKey|सर्व्हर सेटिंगमध्ये बाजारभावाची की भरा|सर्वर सेटिंग में बाज़ार भाव की कुंजी भरें
set Razorpay:KeyId / KeySecret / WebhookSecret|set Razorpay:KeyId / KeySecret / WebhookSecret|सर्व्हर सेटिंगमध्ये रेझरपेच्या की भरा|सर्वर सेटिंग में रेज़रपे की कुंजियाँ भरें
Act.View|View|पाहणे|देखना
Act.Add|Add|जोडणे|जोड़ना
Act.Edit|Edit|बदलणे|बदलना
Act.Delete|Delete|काढणे|हटाना
Act.Approve|Approve|मंजुरी|मंज़ूरी
Act.Reject|Reject|नाकारणे|अस्वीकार
Act.Print|Print|छापणे|छापना
Act.Export|Export|बाहेर काढणे|निर्यात
Act.Import|Import|आत आणणे|आयात
Act.Download|Download|डाउनलोड|डाउनलोड
Act.Manage|Manage|व्यवस्थापन|प्रबंधन
Act.Assign|Assign|नेमणूक|सौंपना
Mod.Dashboard|Dashboard|डॅशबोर्ड|डैशबोर्ड
Mod.Farms|Farms|शेत|खेत
Mod.Plots|Plots|प्लॉट|प्लॉट
Mod.Crops|Crops|पिके|फ़सलें
Mod.Diary|Diary|डायरी|डायरी
Mod.Spray|Spray|फवारणी|छिड़काव
Mod.Fertilizer|Fertilizer|खत|उर्वरक
Mod.Irrigation|Irrigation|सिंचन|सिंचाई
Mod.Finance|Finance|हिशोब|हिसाब
Mod.Labour|Labour|मजूर|मज़दूर
Mod.Inventory|Inventory|साठा|भंडार
Mod.Harvest|Harvest|काढणी|कटाई
Mod.Sales|Sales|विक्री|बिक्री
Mod.Loans|Loans|कर्ज|कर्ज़
Mod.Reports|Reports|अहवाल|रिपोर्ट
Mod.Admin|Admin|प्रशासन|प्रशासन
Mod.Roles|Roles|भूमिका|भूमिकाएँ
Mod.Subscriptions|Subscriptions|सदस्यता|सदस्यता
Mod.Soil|Soil|माती तपासणी|मिट्टी जाँच
Mod.Schemes|Schemes|योजना|योजनाएँ
Mod.Marketplace|Marketplace|बाजारपेठ|बाज़ार
Mod.Shops|Shops|दुकाने|दुकानें
Mod.Equipment|Equipment|अवजारे|उपकरण
Mod.Experts|Experts|तज्ज्ञ|विशेषज्ञ
Mod.Community|Community|शेतकरी गट|किसान समुदाय
Mod.Livestock|Livestock|पशुधन|पशुधन
Mod.Documents|Documents|कागदपत्रे|दस्तावेज़
Mod.Support|Support|मदत|सहायता
Mod.Assistant|Assistant|एआय सहाय्यक|एआई सहायक
Mod.Weather|Weather|हवामान|मौसम
Mod.Notifications|Notifications|सूचना|सूचनाएँ
Mod.Khata|Khata|उधारी वही|उधार बही
Mod.Vets|Vets|पशुवैद्य|पशु चिकित्सक
Enum.SuperAdmin|Super Admin|मुख्य प्रशासक|मुख्य प्रशासक
Enum.FarmManager|Farm Manager|शेत व्यवस्थापक|फार्म मैनेजर
Enum.FarmWorker|Farm Worker|शेतमजूर|खेत मज़दूर
Enum.FamilyMember|Family Member|कुटुंब सदस्य|परिवार सदस्य
Enum.ShopOwner|Shop Owner|दुकानदार|दुकानदार
Enum.SupportAdmin|Support Admin|मदत प्रशासक|सहायता प्रशासक
Enum.Veterinarian|Veterinarian|पशुवैद्य|पशु चिकित्सक
Enum.DairyOwner|Dairy owner|डेअरी चालक|डेयरी संचालक
Enum.Dairy|Milk dairy|दूध डेअरी|दूध डेयरी
Ent.Tenant|Tenant|खाते|खाता
Ent.Farm|Farm|शेत|खेत
Ent.Plot|Plot|प्लॉट|प्लॉट
Ent.Crop|Crop|पीक|फ़सल
Ent.FinanceTransaction|FinanceTransaction|व्यवहार|लेन-देन
Ent.InventoryItem|InventoryItem|साठा वस्तू|भंडार वस्तु
Ent.Notification|Notification|सूचना|सूचना
Ent.LoginHistory|LoginHistory|लॉगिन नोंद|लॉगिन रिकॉर्ड
Ent.TenantSubscription|TenantSubscription|सदस्यता|सदस्यता
Ent.ShopProfile|ShopProfile|दुकान प्रोफाईल|दुकान प्रोफ़ाइल
Ent.ExpertProfile|ExpertProfile|तज्ज्ञ प्रोफाईल|विशेषज्ञ प्रोफ़ाइल
Ent.VetProfile|VetProfile|डॉक्टर प्रोफाईल|डॉक्टर प्रोफ़ाइल
Ent.VetMedicine|VetMedicine|औषध|दवा
Ent.GovScheme|GovScheme|सरकारी योजना|सरकारी योजना
Ent.EquipmentListing|EquipmentListing|अवजार नोंद|उपकरण सूची
Trader|Trader|व्यापारी|व्यापारी
Equipment provider|Equipment provider|अवजार सेवा|उपकरण सेवा
Audit|Audit|कामकाज नोंद|गतिविधि लॉग
Bookings|Bookings|बुकिंग|बुकिंग
Integrations|Integrations|जोडण्या|एकीकरण
Plans|Plans|प्लॅन|प्लान
Privacy|Privacy|गोपनीयता|गोपनीयता
Tickets|Tickets|मदत विनंत्या|सहायता अनुरोध
Verify|Verify|पडताळणी|सत्यापन
EC|EC|क्षारता (ई.सी.)|लवणता (ई.सी.)
pH|pH|सामू (पी.एच.)|पी.एच.
EC (dS/m)|EC (dS/m)|क्षारता ई.सी. (डेसिसीमेन्स/मीटर)|लवणता ई.सी. (डेसीसीमेन्स/मीटर)
Val.F.Required|{0}: this is required|{0}: हे भरणे आवश्यक आहे|{0}: यह भरना आवश्यक है
Val.F.Email|{0}: enter a correct email|{0}: योग्य ईमेल लिहा|{0}: सही ईमेल लिखें
Val.F.Range|{0}: must be between {1} and {2}|{0}: {1} ते {2} च्या दरम्यान हवे|{0}: {1} से {2} के बीच होना चाहिए
Val.F.Length|{0}: use {2} to {1} characters|{0}: {2} ते {1} अक्षरे हवीत|{0}: {2} से {1} अक्षर होने चाहिए
Val.F.MaxLength|{0}: at most {1} characters|{0}: जास्तीत जास्त {1} अक्षरे|{0}: अधिकतम {1} अक्षर
Val.F.MinLength|{0}: at least {1} characters|{0}: किमान {1} अक्षरे|{0}: कम से कम {1} अक्षर
Val.F.Phone|{0}: enter a correct number|{0}: योग्य नंबर लिहा|{0}: सही नंबर लिखें
Val.F.Compare|{0}: does not match|{0}: जुळत नाही|{0}: मेल नहीं खाता
Val.F.Format|{0}: not in the right form|{0}: योग्य स्वरूपात लिहा|{0}: सही रूप में लिखें
Id.DefaultError|Something went wrong|काहीतरी चुकले|कुछ गलत हुआ
Id.DuplicateEmail|This email is already registered|हा ईमेल आधीच नोंदलेला आहे|यह ईमेल पहले से दर्ज है
Id.InvalidEmail|Enter a correct email|योग्य ईमेल लिहा|सही ईमेल लिखें
Id.PasswordTooShort|The password is too short|पासवर्ड खूप लहान आहे|पासवर्ड बहुत छोटा है
Id.PasswordRequiresDigit|The password needs a number|पासवर्डमध्ये एक अंक हवा|पासवर्ड में एक अंक चाहिए
Id.PasswordRequiresLower|The password needs a small letter|पासवर्डमध्ये लहान इंग्रजी अक्षर हवे|पासवर्ड में छोटा अंग्रेज़ी अक्षर चाहिए
Id.PasswordRequiresUpper|The password needs a capital letter|पासवर्डमध्ये मोठे इंग्रजी अक्षर हवे|पासवर्ड में बड़ा अंग्रेज़ी अक्षर चाहिए
Id.PasswordRequiresNonAlphanumeric|The password needs a symbol|पासवर्डमध्ये एक चिन्ह हवे|पासवर्ड में एक चिह्न चाहिए
Field.Amount|Amount|रक्कम|राशि
Field.AnnualBudget|Annual budget|वार्षिक अंदाजपत्रक|वार्षिक बजट
Field.AnnualInterestPercent|Yearly interest %|वार्षिक व्याज %|वार्षिक ब्याज %
Field.AreaAcres|Area (acres)|क्षेत्र (एकर)|क्षेत्र (एकड़)
Field.Body|Message|संदेश|संदेश
Field.Commission|Commission|कमिशन|कमीशन
Field.Cost|Cost|खर्च|खर्च
Field.Crop|Crop|पीक|फ़सल
Field.DamagedKg|Damaged (kg)|खराब (किलो)|खराब (किलो)
Field.Date|Date|तारीख|तारीख
Field.DeliveryCharge|Delivery charge|पोहोच खर्च|डिलीवरी खर्च
Field.DieselLiters|Diesel (litres)|डिझेल (लिटर)|डीज़ल (लीटर)
Field.Disease|Disease|आजार|बीमारी
Field.District|District|जिल्हा|ज़िला
Field.DurationHours|Hours|तास|घंटे
Field.ElectricityUnits|Electricity units|वीज युनिट|बिजली यूनिट
Field.Email|Mobile number or email|मोबाईल नंबर किंवा ईमेल|मोबाइल नंबर या ईमेल
Field.End|End|शेवट|समाप्ति
Field.EndDate|End date|शेवटची तारीख|अंतिम तारीख
Field.EquipmentCost|Equipment cost|अवजार खर्च|उपकरण खर्च
Field.ExpectedPricePerKg|Expected price per kg|अपेक्षित भाव प्रति किलो|अपेक्षित भाव प्रति किलो
Field.ExpectedYieldKg|Expected yield (kg)|अपेक्षित उत्पादन (किलो)|अपेक्षित उपज (किलो)
Field.FarmerName|Farmer name|शेतकऱ्याचे नाव|किसान का नाम
Field.FeeInr|Fee|शुल्क|शुल्क
Field.FullName|Full name|पूर्ण नाव|पूरा नाम
Field.GrowthStage|Growth stage|पिकाची अवस्था|फ़सल की अवस्था
Field.Insurer|Insurance company|विमा कंपनी|बीमा कंपनी
Field.LabourCost|Labour cost|मजुरी खर्च|मज़दूरी खर्च
Field.Lender|Lender|कर्ज देणारा|कर्ज़ देने वाला
Field.Message|Message|संदेश|संदेश
Field.MinStock|Minimum stock|किमान साठा|न्यूनतम स्टॉक
Field.Mrp|MRP|छापील किंमत|अधिकतम खुदरा मूल्य
Field.Name|Name|नाव|नाम
Field.OvertimeHours|Overtime hours|जादा तास|अतिरिक्त घंटे
Field.OvertimeRate|Overtime rate|जादा तासाचा दर|अतिरिक्त घंटे की दर
Field.PackSize|Pack size|पॅक आकार|पैक आकार
Field.PackUnit|Pack unit|पॅक एकक|पैक इकाई
Field.Packaging|Packaging|पॅकिंग|पैकिंग
Field.Paid|Paid|दिलेली रक्कम|दी गई राशि
Field.PaidAmount|Paid amount|दिलेली रक्कम|दी गई राशि
Field.Password|Password|पासवर्ड|पासवर्ड
Field.Phone|Mobile number|मोबाईल नंबर|मोबाइल नंबर
Field.PolicyNumber|Policy number|पॉलिसी क्रमांक|पॉलिसी नंबर
Field.PreferredDate|Preferred date|सोयीची तारीख|पसंदीदा तारीख
Field.Premium|Premium|हप्ता|प्रीमियम
Field.Price|Price|भाव|भाव
Field.PricePerKg|Price per kg|भाव प्रति किलो|भाव प्रति किलो
Field.Principal|Loan amount|कर्ज रक्कम|कर्ज़ राशि
Field.Problem|Problem|त्रास|समस्या
Field.Qualification|Qualification|शिक्षण|योग्यता
Field.Quantity|Quantity|प्रमाण|मात्रा
Field.QuantityKg|Quantity (kg)|वजन (किलो)|वज़न (किलो)
Field.Rate|Rate|दर|दर
Field.RatePerDay|Rate per day|दिवसाचा दर|प्रति दिन दर
Field.RatePerHour|Rate per hour|तासाचा दर|प्रति घंटा दर
Field.RatePerKg|Rate per kg|किलोचा दर|प्रति किलो दर
Field.RegistrationNumber|Registration number|नोंदणी क्रमांक|पंजीकरण नंबर
Field.SellRate|Selling rate|विक्री दर|बिक्री दर
Field.SprayDate|Spray date|फवारणीची तारीख|छिड़काव की तारीख
Field.Start|Start|सुरुवात|शुरू
Field.StartDate|Start date|सुरुवातीची तारीख|शुरू की तारीख
Field.Subject|Subject|विषय|विषय
Field.SumInsured|Sum insured|विमा रक्कम|बीमा राशि
Field.Supplier|Supplier|पुरवठादार|आपूर्तिकर्ता
Field.Taluka|Taluka|तालुका|तालुका
Field.TenureMonths|Months|महिने|महीने
Field.Title|Title|शीर्षक|शीर्षक
Field.Transport|Transport|वाहतूक|परिवहन
Field.TransportCost|Transport cost|वाहतूक खर्च|परिवहन खर्च
Field.Unit|Unit|एकक|इकाई
Field.UnitCost|Unit cost|एकक खर्च|प्रति इकाई खर्च
Field.UnitsWorked|Work done|केलेले काम|किया गया काम
Field.Village|Village|गाव|गाँव
Field.VisitFee|Visit fee|भेट शुल्क|विज़िट शुल्क
Field.WastageKg|Wastage (kg)|वाया (किलो)|बर्बाद (किलो)
Field.WaterLiters|Water (litres)|पाणी (लिटर)|पानी (लीटर)
Val.Consent|Please accept the terms to continue|पुढे जाण्यासाठी संमती द्या|आगे बढ़ने के लिए सहमति दें
MB|MB|एमबी|एमबी
Vp.Pay|I paid the doctor|डॉक्टरला पैसे दिले|डॉक्टर को पैसे दिए
Vp.Amount|Amount|रक्कम|राशि
Vp.Mode|Paid by|कसे दिले|कैसे दिए
Vp.Cash|Cash|रोख|नकद
Vp.Upi|UPI|यूपीआय|यूपीआई
Vp.Bank|Bank|बँक|बैंक
Vp.Hint|The doctor gets this at once. The balance goes down after the doctor confirms it.|डॉक्टरला लगेच कळेल. डॉक्टरने 'मिळाले' म्हटल्यावर बाकी कमी होईल.|डॉक्टर को तुरंत पता चलेगा. डॉक्टर के 'मिले' कहने पर बाकी घटेगी.
Vp.Receipts|Payment receipts|पैशांच्या पावत्या|भुगतान रसीदें
Vp.Receipt|Receipt|पावती|रसीद
Vp.Got|Money received|पैसे मिळाले|पैसे मिले
Vp.NotGot|Not received|मिळाले नाहीत|नहीं मिले
Vp.S.Waiting|Waiting for doctor|डॉक्टरांची खात्री बाकी|डॉक्टर की पुष्टि बाकी
Vp.S.Received|Received|मिळाले|मिले
Vp.S.NotReceived|Not received|मिळाले नाहीत|नहीं मिले
Vp.NewPayment|A farmer paid you|शेतकऱ्याने पैसे दिल्याचे कळवले|किसान ने भुगतान बताया
Vp.Confirmed|Doctor confirmed your payment|डॉक्टरांना तुमचे पैसे मिळाले|डॉक्टर को आपका भुगतान मिला
Vp.Refused|Doctor says the money has not arrived|डॉक्टर म्हणतात पैसे मिळाले नाहीत|डॉक्टर के अनुसार पैसे नहीं मिले
Vp.Photos|Animal photos (optional, up to 5)|जनावराचे फोटो (ऐच्छिक, ५ पर्यंत)|पशु के फोटो (वैकल्पिक, 5 तक)
Adm.Menu|Menus|मेनू|मेनू
Adm.MenuHint|Tick the menus this user should see. An unticked menu is hidden and its pages are closed to them. Only menus allowed by their role are listed.|या वापरकर्त्याला दिसायला हवेत ते मेनू निवडा. न निवडलेला मेनू दिसणार नाही आणि त्याची पानंही उघडणार नाहीत. त्यांच्या भूमिकेला परवानगी असलेलेच मेनू इथे आहेत.|इस उपयोगकर्ता को जो मेनू दिखने चाहिए उन्हें चुनें. न चुना गया मेनू नहीं दिखेगा और उसके पन्ने भी नहीं खुलेंगे. केवल भूमिका की अनुमति वाले मेनू यहाँ हैं.
Chat.VSub|For your practice|तुमच्या दवाखान्यासाठी|आपके दवाखाने के लिए
Chat.VHello|Hello doctor. Ask about your visits, dues, earnings or medicines.|नमस्कार डॉक्टर. भेटी, बाकी, कमाई किंवा औषध साठ्याबद्दल विचारा.|नमस्ते डॉक्टर. विज़िट, बकाया, कमाई या दवा स्टॉक के बारे में पूछें.
Chat.V1|Which visits are waiting today?|आज कोणत्या भेटी बाकी आहेत?|आज कौन-सी विज़िट बाकी हैं?
Dy.CameToday|Members who brought milk today|आज दूध आणलेले सभासद|आज दूध लाने वाले सदस्य
Dy.TodayMix|Today's cow and buffalo milk (litres)|आजचं गाय आणि म्हैस दूध (लिटर)|आज का गाय और भैंस का दूध (लीटर)
Ui.Grid|Cards|कार्ड|कार्ड
Ui.List|List|यादी|सूची
Rl.MyFarm|My farm / Main|माझं शेत / मुख्य|मेरा खेत / मुख्य
Rl.Ready|Ready list|तयार यादी|तैयार सूची
Pw.Title|Change password|पासवर्ड बदला|पासवर्ड बदलें
Pw.Current|Current password|सध्याचा पासवर्ड|मौजूदा पासवर्ड
Pw.New|New password|नवीन पासवर्ड|नया पासवर्ड
Pw.Again|New password again|नवीन पासवर्ड पुन्हा|नया पासवर्ड दोबारा
Pw.Temp|Temporary password|तात्पुरता पासवर्ड|अस्थायी पासवर्ड
Pw.Reset|Set password|पासवर्ड द्या|पासवर्ड दें
Pw.Mismatch|The two new passwords are not the same.|दोन्ही नवीन पासवर्ड सारखे नाहीत.|दोनों नए पासवर्ड एक जैसे नहीं हैं.
Pw.Wrong|The current password is wrong.|सध्याचा पासवर्ड चुकीचा आहे.|मौजूदा पासवर्ड गलत है.
Pw.Weak|This password is too weak. Use at least 8 characters with a capital letter, a small letter, a number and a symbol.|पासवर्ड कमकुवत आहे. किमान ८ अक्षरं वापरा: मोठं अक्षर, लहान अक्षर, अंक आणि चिन्ह.|पासवर्ड कमज़ोर है. कम से कम 8 अक्षर रखें: बड़ा अक्षर, छोटा अक्षर, अंक और चिन्ह.
Acc.NewUser|New user|नवीन वापरकर्ता|नया उपयोगकर्ता
Bk.Take|Back up the database now|आत्ता database backup घ्या|अभी database backup लें
Bk.Done|Backup saved on the server:|Backup सर्व्हरवर जतन झाला:|Backup सर्वर पर सहेजा गया:
Bk.Failed|The backup could not be made. Check the database server permissions.|Backup घेता आला नाही. Database server च्या परवानग्या तपासा.|Backup नहीं बन सका. Database server की अनुमतियाँ जाँचें.
Bk.Unsupported|Backup from the app is not available for this database.|या database साठी अ‍ॅपमधून backup उपलब्ध नाही.|इस database के लिए ऐप से backup उपलब्ध नहीं है.
Rec.Edit|Correct|दुरुस्त करा|सुधारें
Rec.Remove|Remove|काढा|हटाएँ
Rec.Removed|Removed|काढलं|हटा दिया
Rec.Sure|Remove this record? Its expense entry and used stock will be reversed.|ही नोंद काढायची? तिचा खर्च आणि वापरलेला साठा परत होईल.|यह प्रविष्टि हटाएँ? इसका खर्च और इस्तेमाल हुआ स्टॉक वापस होगा.
Rec.CropInUse|This crop has records. Remove them first, or untick Active.|या पिकाच्या नोंदी आहेत. आधी त्या काढा, किंवा सुरू ची खूण काढा.|इस फसल की प्रविष्टियाँ हैं. पहले उन्हें हटाएँ, या सक्रिय का निशान हटाएँ.
Rec.ItemInUse|This item has been bought or used, so it cannot be removed.|हे साहित्य खरेदी किंवा वापरलं आहे, म्हणून काढता येत नाही.|यह सामान खरीदा या इस्तेमाल हुआ है, इसलिए हटाया नहीं जा सकता.
Rec.WorkerDue|Pay this worker the pending wages first.|आधी या मजुराची बाकी मजुरी द्या.|पहले इस मज़दूर की बकाया मज़दूरी दें.
Rec.Booked|This equipment has open bookings.|या अवजाराचं बुकिंग चालू आहे.|इस उपकरण की बुकिंग चालू है.
Rec.Amount|Amount ₹|रक्कम ₹|रकम ₹
Rec.Area|Service area|सेवा क्षेत्र|सेवा क्षेत्र
Rec.Pack|Pack size|पॅक आकार|पैक आकार
Sc.Stock|Shop stock|दुकान साठा|दुकान स्टॉक
Sc.Bills|Counter bills|काउंटर बिलं|काउंटर बिल
Sc.NewBill|New bill|नवीन बिल|नया बिल
Sc.Make|Make bill|बिल बनवा|बिल बनाएँ
Sc.Empty|Enter a quantity for at least one product.|किमान एका उत्पादनाचं प्रमाण भरा.|कम से कम एक उत्पाद की मात्रा भरें.
Tc.Chat|Chat|गप्पा|बातचीत
Tc.Send|Send|पाठवा|भेजें
Tc.New|New message about an offer|ऑफरबद्दल नवीन संदेश|ऑफ़र के बारे में नया संदेश
Cal.Title|Calendar|कॅलेंडर|कैलेंडर
Find.Title|Search|शोध|खोज
Th.Top|Menu on top|मेनू वरती|मेनू ऊपर
Ui.PhotoCredits|Photo credits|फोटो श्रेय|फोटो श्रेय
Push.Tap|Tap to hear the notification|सूचनेचा आवाज ऐकण्यासाठी इथे दाबा|सूचना की आवाज़ सुनने के लिए यहाँ दबाएँ
Th.P.Mati|Soil|माती|मिट्टी
Find.Hint|Search your records…|तुमच्या नोंदी शोधा…|अपनी प्रविष्टियाँ खोजें…
Common.ShowAll|Show all|सर्व दाखवा|सभी दिखाएँ
Dy.PeriodFrom|From date|पासून तारीख|से तारीख
Dy.PeriodTo|To date|पर्यंत तारीख|तक तारीख
Enum.DairyStaff|Dairy staff|डेअरी कामगार|डेयरी कर्मचारी
Dy.Payouts|Pay a whole cycle|सगळ्यांचं पेमेंट|सभी का भुगतान
Dy.Expenses|Running costs|डेअरी खर्च|डेयरी खर्च
Dy.ExpElectricity|Electricity|वीज|बिजली
Dy.ExpTransport|Transport|वाहतूक|परिवहन
Dy.ExpSalary|Salary|पगार|वेतन
Dy.ExpOther|Other|इतर|अन्य
Dy.Locked|This period is locked.|हा कालावधी लॉक केलेला आहे.|यह अवधि लॉक है.
Dy.LockTitle|Lock bills|बिल लॉक|बिल लॉक
Dy.LockHint|Entries up to the chosen day can no longer be added or removed. Clear the date and save to open again.|निवडलेल्या तारखेपर्यंतच्या नोंदी जोडता किंवा काढता येणार नाहीत. पुन्हा उघडण्यासाठी तारीख रिकामी करून जतन करा.|चुनी हुई तारीख तक की प्रविष्टियाँ जोड़ी या हटाई नहीं जा सकेंगी. दोबारा खोलने के लिए तारीख खाली करके सहेजें.
Dy.LockedUpto|Locked up to|लॉक तारीख|लॉक तारीख
Dy.LockPast|Only past days can be locked.|फक्त मागील तारखा लॉक करता येतात.|केवल बीती तारीखें लॉक हो सकती हैं.
Dy.BulkBonus|Bonus for all members|सगळ्या सभासदांना बोनस|सभी सदस्यों को बोनस
Dy.PerLitre|₹ per litre|प्रति लिटर ₹|प्रति लीटर ₹
Dy.MinFat|Minimum average fat|किमान सरासरी फॅट|न्यूनतम औसत फैट
Dy.ConfirmBonus|Add this bonus to every eligible member?|पात्र सगळ्या सभासदांना हा बोनस जमा करायचा का?|सभी पात्र सदस्यों को यह बोनस दें?
Dy.BonusGiven|Members given a bonus|बोनस मिळालेले सभासद|बोनस पाने वाले सदस्य
Dy.ToUnion|Sent to union|संघाला गेलेलं|संघ को भेजा
Dy.ToCustomers|Given to customers|ग्राहकांना दिलेलं|ग्राहकों को दिया
Dy.Gap|Milk not accounted for|हिशोब न लागलेलं दूध|बिना हिसाब का दूध
Dy.GapHint|Collected minus union and customers. Includes milk used for products.|संकलन वजा संघ आणि ग्राहक. पदार्थांसाठी वापरलेलं दूध यात आहे.|संकलन घटा संघ और ग्राहक. उत्पादों का दूध इसमें शामिल है.
Dy.BankList|Bank list (CSV)|बँक यादी (CSV)|बैंक सूची (CSV)
Dy.PayAllHint|Pay the money yourself, then tick the members and record it. This does not transfer money.|पैसे तुम्ही स्वतः द्या, मग सभासद निवडून नोंद करा. यातून पैसे ट्रान्सफर होत नाहीत.|पैसे स्वयं दें, फिर सदस्य चुनकर दर्ज करें. इससे पैसे ट्रांसफर नहीं होते.
Dy.RecordPaid|Record as paid|पैसे दिल्याची नोंद करा|भुगतान दर्ज करें
Dy.ConfirmPayAll|Record these members as paid?|निवडलेल्या सभासदांना पैसे दिल्याची नोंद करायची का?|चुने हुए सदस्यों का भुगतान दर्ज करें?
Dy.ChooseMember|Choose at least one member.|किमान एक सभासद निवडा.|कम से कम एक सदस्य चुनें.
Dy.Installment|Advance installment per bill (₹)|प्रत्येक बिलातून उचल हप्ता (₹)|हर बिल से अग्रिम किस्त (₹)
Dy.Alerts|Please check|तपासणी करा|जाँच करें
Dy.LowFat|Fat lower than usual|फॅट नेहमीपेक्षा कमी|फैट सामान्य से कम
Dy.LowSnf|SNF lower than usual|SNF नेहमीपेक्षा कमी|SNF सामान्य से कम
Dy.LessMilk|Much less milk|दूध खूप घटलं|दूध काफ़ी घटा
Dy.AlertHint|A change is not proof of anything. Check the milk and ask the member.|बदल म्हणजे पुरावा नाही. दूध तपासा आणि सभासदाला विचारा.|बदलाव कोई प्रमाण नहीं है. दूध जाँचें और सदस्य से पूछें.
Dy.Staff|Collection staff|संकलन कामगार|संकलन कर्मचारी
Dy.StaffHint|Staff sign in with their mobile number and can only record milk. They cannot see balances or change rates.|कामगार मोबाईल नंबरने लॉगिन करतात आणि फक्त दूध नोंदवू शकतात. बाकी पाहू किंवा दर बदलू शकत नाहीत.|कर्मचारी मोबाइल नंबर से लॉगिन करते हैं और केवल दूध दर्ज कर सकते हैं.
Dy.AddStaff|Add staff|कामगार जोडा|कर्मचारी जोड़ें
Dy.StaffLimit|At most 5 staff accounts.|जास्तीत जास्त ५ कामगार खाती.|अधिकतम 5 कर्मचारी खाते.
Dy.WeakPassword|Use a stronger password (capital, small letter, number).|मजबूत पासवर्ड वापरा (मोठं व लहान अक्षर, अंक).|मज़बूत पासवर्ड रखें (बड़ा, छोटा अक्षर, अंक).
Dy.LinkCode|Linking code|जोडणी कोड|जोड़ने का कोड
Dy.LinkHint|Give this code to the member. They enter it in My dairy milk to see their account.|हा कोड सभासदाला द्या. त्यांनी "माझं डेअरी दूध" मध्ये टाकला की त्यांचं खातं दिसेल.|यह कोड सदस्य को दें. "मेरा डेयरी दूध" में डालने पर उनका खाता दिखेगा.
Dy.Linked|Account linked|खातं जोडलं|खाता जुड़ा
Dy.NewCode|New code|नवीन कोड|नया कोड
Dy.ConfirmNewCode|The member will be disconnected and must enter the new code. Continue?|सभासदाची जोडणी तुटेल आणि नवीन कोड टाकावा लागेल. पुढे जायचं?|सदस्य का जुड़ाव हटेगा और नया कोड डालना होगा. जारी रखें?
Dy.Card|Member card|सभासद कार्ड|सदस्य कार्ड
Dy.EnterCode|A dairy has your number. Enter the 6-digit code it gave you.|एका डेअरीत तुमचा नंबर आहे. डेअरीने दिलेला ६ अंकी कोड टाका.|एक डेयरी में आपका नंबर है. डेयरी का दिया 6 अंकों का कोड डालें.
Dy.LinkButton|Connect|जोडा|जोड़ें
Dy.BadCode|The code does not match.|कोड जुळत नाही.|कोड मेल नहीं खाता.
Dy.Speak|Speak|बोलून भरा|बोलकर भरें
Dy.SpeakHint|Press Speak and answer one figure at a time: code, litres, fat, SNF. Say "save" at the end, or "back" to correct.|"बोलून भरा" दाबा आणि एकेक आकडा सांगा: कोड, लिटर, फॅट, SNF. शेवटी "जतन" म्हणा; चुकल्यास "मागे" म्हणा.|"बोलकर भरें" दबाएँ और एक-एक अंक बताएँ: कोड, लीटर, फैट, SNF. अंत में "सहेजें" कहें; गलती हो तो "पीछे" कहें.
Dy.AskCode|Say the member code|सभासद कोड सांगा|सदस्य कोड बताएँ
Dy.AskLitres|Say the litres|किती लिटर ते सांगा|कितने लीटर बताएँ
Dy.AskFat|Say the fat|फॅट सांगा|फैट बताएँ
Dy.AskSnf|Say the SNF, or "yes" to keep it|SNF सांगा, किंवा तेच ठेवायला "हो" म्हणा|SNF बताएँ, या वही रखने को "हाँ" कहें
Dy.AskSave|Check the figures, then say "save"|आकडे तपासा आणि "जतन" म्हणा|अंक जाँचें और "सहेजें" कहें
Dy.NoMic|Speaking works in the Chrome browser.|बोलून भरण्यासाठी Chrome ब्राउझर वापरा.|बोलकर भरने के लिए Chrome ब्राउज़र इस्तेमाल करें.
Dy.MicBlocked|The microphone is blocked. Allow it in the browser (needs https).|माईक बंद आहे. ब्राउझरमध्ये परवानगी द्या (https लागते).|माइक बंद है. ब्राउज़र में अनुमति दें (https चाहिए).
Dy.MicNet|Voice needs the internet. Type the figures for now.|आवाज ओळखायला इंटरनेट लागते. आत्ता आकडे टाइप करा.|आवाज़ पहचान के लिए इंटरनेट चाहिए. अभी अंक टाइप करें.
Dy.LastTime|Last time|मागच्या वेळी|पिछली बार
Dy.SameAgain|Fill the same|तेच भरा|वही भरें
Dy.CodeFixed|The code is given automatically and never changes.|कोड आपोआप मिळतो आणि कधीही बदलत नाही.|कोड अपने आप मिलता है और कभी नहीं बदलता.
Dy.NextCode|This member's code will be|या सभासदाचा कोड असेल|इस सदस्य का कोड होगा
Dy.More|More details (optional)|अधिक माहिती (ऐच्छिक)|और जानकारी (वैकल्पिक)
Dy.RateEasy|Just type your price and press Save|फक्त तुमचा दर भरा आणि जतन करा|बस अपना दर भरें और सहेजें
Dy.RateEasyHint|Fat, SNF and the steps are already filled with usual values. Change them only if your dairy uses different ones.|फॅट, SNF आणि वाढ-घट नेहमीच्या आकड्यांनी आधीच भरली आहे. तुमच्या डेअरीचे वेगळे असतील तरच बदला.|फैट, SNF और घट-बढ़ सामान्य अंकों से पहले से भरे हैं. आपकी डेयरी के अलग हों तभी बदलें.
Dy.RateMissing|Price not set|दर भरलेला नाही|दर नहीं भरा
Dy.PriceFor|Price of milk at fat / SNF|या फॅट / SNF च्या दुधाचा दर|इस फैट / SNF के दूध का दर
Dy.RateAdvanced|Change fat, SNF or steps|फॅट, SNF किंवा वाढ-घट बदला|फैट, SNF या घट-बढ़ बदलें
Dy.RateHistory|Saved rates|जतन केलेले दर|सहेजे हुए दर
Dy.HowIn|Feed arrived: press "Came in"|माल आला की "माल आला" दाबा|माल आए तो "माल आया" दबाएँ
Dy.HowGive|Gave it to a member: press "Give to member"|सभासदाला दिले की "सभासदाला द्या" दाबा|सदस्य को दें तो "सदस्य को दें" दबाएँ
Dy.HowBill|The money is taken from their milk bill by itself|पैसे त्यांच्या दूध बिलातून आपोआप वजा होतात|पैसे उनके दूध बिल से अपने आप कटते हैं
Dy.StockItems|Items|वस्तू|वस्तुएँ
Dy.StockValue|Value of stock|साठ्याची किंमत|स्टॉक का मूल्य
Dy.RunningOut|Running out|संपत आले|खत्म होने वाला
Dy.StockIn|Came in|माल आला|माल आया
Dy.GiveMember|Give to member|सभासदाला द्या|सदस्य को दें
Dy.StockOut|Spoiled / reduce|खराब / कमी करा|खराब / घटाएँ
Dy.HowMuchCame|How much came|किती आला|कितना आया
Dy.WhichMember|Which member|कोणाला|किसे
Dy.StockOutHint|Why it is less|कमी का झाले|कम क्यों हुआ
Dy.PickItem|Press a name, then enter quantity and price.|नावावर दाबा, मग किती आहे आणि भाव भरा.|नाम पर दबाएँ, फिर मात्रा और भाव भरें.
Dy.HaveNow|How much you have now|आत्ता किती आहे|अभी कितना है
Dy.StockLog|In and out record|आवक-जावक नोंद|आवक-जावक रिकॉर्ड
Dy.SayAgain|Say it again|पुन्हा बोला|फिर बोलें
Dy.Scan|Scan card|कार्ड स्कॅन|कार्ड स्कैन
Dy.NotYet|No milk yet this shift|या वेळी अजून दूध न आलेले|इस पाली में दूध नहीं आया
Dy.LastReceipt|Print last receipt|शेवटची पावती|आख़िरी रसीद
Dy.Receipt|Receipt|पावती|रसीद
Dy.OfflineQueued|Waiting to be sent|पाठवायच्या बाकी नोंदी|भेजने को बाकी प्रविष्टियाँ
Dy.SavedOffline|Saved on this phone. It will be sent when the network returns.|फोनवर साठवलं. नेटवर्क आलं की पाठवलं जाईल.|फ़ोन पर सहेजा. नेटवर्क आने पर भेजा जाएगा.
Dy.AnimalProfit|Profit per animal|जनावरानुसार नफा|पशु अनुसार लाभ
Dy.AnimalHint|Uses your own Milk and Vet records: sold litres × rate, minus feeding and treatment costs.|तुमच्या दूध आणि लसीकरण/उपचार नोंदींवरून: विकलेलं लिटर × दर, वजा चारा आणि उपचार खर्च.|आपके दूध और उपचार रिकॉर्ड से: बेचा लीटर × दर, घटा चारा और इलाज खर्च.
Dy.FeedCost|Feed|चारा|चारा
Dy.CareCost|Treatment|उपचार|इलाज
Dy.CallVet|Call a vet|पशुवैद्य बोलवा|पशु चिकित्सक बुलाएँ
Dy.History|Full history|पूर्ण इतिहास|पूरा इतिहास
Dy.AllTypes|All entries|सर्व नोंदी|सभी प्रविष्टियाँ
Dy.LineMilk|Milk|दूध|दूध
Dy.LineAdvance|Advance taken|घेतलेली उचल|लिया गया अग्रिम
Dy.LineFeed|Feed and purchases|पशुखाद्य व खरेदी|पशु आहार व खरीद
Dy.LineDeduction|Other deductions|इतर कपात|अन्य कटौती
Dy.LineBonus|Bonus|बोनस|बोनस
Dy.LinePayment|Money received|मिळालेले पैसे|मिले हुए पैसे
Dy.DairyOwes|The dairy has to pay|डेअरीकडून येणं आहे|डेयरी से लेना है
Dy.MemberOwes|To be returned to the dairy|डेअरीला देणं आहे|डेयरी को देना है
Dy.Entered|Entered|नोंद केली|दर्ज किया
Dy.Removed|Removed|रद्द केली|रद्द की
Dy.Upi|UPI|UPI|UPI
Dy.Requests|Member requests|सभासद मागण्या|सदस्य अनुरोध
Dy.AskDairy|Ask the dairy|डेअरीकडे मागणी / तक्रार|डेयरी से माँग / शिकायत
Dy.ReqAdvance|Need an advance|उचल हवी|अग्रिम चाहिए
Dy.ReqFeed|Need cattle feed|पशुखाद्य हवं|पशु आहार चाहिए
Dy.ReqComplaint|An entry is wrong|नोंद चुकीची आहे|प्रविष्टि गलत है
Dy.ReqOther|Something else|इतर|अन्य
Dy.StatusPending|Waiting|प्रतीक्षेत|प्रतीक्षा में
Dy.StatusAccepted|Accepted|मंजूर|मंज़ूर
Dy.StatusRejected|Rejected|नामंजूर|नामंज़ूर
Dy.Reply|Reply|उत्तर|जवाब
Dy.Accept|Accept|मंजूर करा|मंज़ूर करें
Dy.Reject|Reject|नामंजूर करा|नामंज़ूर करें
Dy.AdvanceHint|Accepting records this amount as an advance. Enter 0 to accept without recording it.|मंजूर केल्यावर ही रक्कम उचल म्हणून नोंदली जाईल. नोंद न करता मंजूर करण्यासाठी 0 भरा.|मंज़ूर करने पर यह राशि अग्रिम में दर्ज होगी. बिना दर्ज किए मंज़ूर करने के लिए 0 भरें.
Dy.Answered|This request has already been answered.|या मागणीला आधीच उत्तर दिलं आहे.|इस अनुरोध का जवाब पहले ही दिया जा चुका है.
Dy.TooMany|Wait for the dairy to answer your earlier requests.|आधीच्या मागण्यांना डेअरीचं उत्तर येऊ द्या.|पहले के अनुरोधों का जवाब आने दें.
Dy.RequestSent|Sent to the dairy.|डेअरीकडे पाठवलं.|डेयरी को भेज दिया.
Dy.NotifyRequest|New request from a member|सभासदाची नवीन मागणी|सदस्य का नया अनुरोध
Dy.NotifyAccepted|The dairy accepted your request|डेअरीने तुमची मागणी मंजूर केली|डेयरी ने आपका अनुरोध मंज़ूर किया
Dy.NotifyRejected|The dairy rejected your request|डेअरीने तुमची मागणी नामंजूर केली|डेयरी ने आपका अनुरोध नामंज़ूर किया
Acc.Dairy|Milk dairy|दूध डेअरी|दूध डेयरी
Dy.Title|Dairy management|डेअरी व्यवस्थापन|डेयरी प्रबंधन
Dy.Collect|Milk collection|दूध संकलन|दूध संकलन
Dy.Members|Members|सभासद|सदस्य
Dy.Customers|Milk customers|दूध ग्राहक|दूध ग्राहक
Dy.Sales|Sales|विक्री|बिक्री
Dy.Stock|Feed & stock|पशुखाद्य साठा|पशु आहार स्टॉक
Dy.Rates|Rate chart|दर तक्ता|दर तालिका
Dy.Reports|Bills & reports|बिले व अहवाल|बिल और रिपोर्ट
Dy.Messages|Messages|संदेश|संदेश
Dy.Settings|Dairy details|डेअरी माहिती|डेयरी जानकारी
Dy.MyMilk|My dairy milk|माझं डेअरी दूध|मेरा डेयरी दूध
Dy.TodayMilk|Today's milk|आजचं दूध|आज का दूध
Dy.TodayAmount|Today's milk value|आजच्या दुधाची रक्कम|आज के दूध की राशि
Dy.AvgFat|Average fat|सरासरी फॅट|औसत फैट
Dy.ToPay|To pay members|सभासदांना देणं|सदस्यों को देना
Dy.ToReceive|To receive|येणं बाकी|लेना बाकी
Dy.CustomerToday|Delivered today:|आज घरपोच:|आज वितरण:
Dy.Last14|Milk in the last 14 days (litres)|मागील १४ दिवसांचं दूध (लिटर)|पिछले 14 दिन का दूध (लीटर)
Dy.LowStock|Low stock|कमी साठा|कम स्टॉक
Dy.Cow|Cow|गाय|गाय
Dy.Buffalo|Buffalo|म्हैस|भैंस
Dy.ShiftMorning|Morning|सकाळ|सुबह
Dy.ShiftEvening|Evening|संध्याकाळ|शाम
Dy.Show|Show|दाखवा|दिखाएँ
Dy.Code|Code|कोड|कोड
Dy.MilkType|Milk type|दुधाचा प्रकार|दूध का प्रकार
Dy.Litres|Litres|लिटर|लीटर
Dy.Rate|Rate (₹/L)|दर (₹/लिटर)|दर (₹/लीटर)
Dy.Delete|Remove|काढा|हटाएँ
Dy.ConfirmDelete|Remove this entry?|ही नोंद काढायची का?|यह प्रविष्टि हटाएँ?
Dy.NoMember|No active member has this code.|या कोडचा सक्रिय सभासद नाही.|इस कोड का सक्रिय सदस्य नहीं है.
Dy.BadEntry|Please check the values entered.|भरलेले आकडे तपासा.|भरे गए मान जाँचें.
Dy.NoRate|Add a rate for this milk type first.|आधी या दुधासाठी दर तक्ता भरा.|पहले इस दूध के लिए दर भरें.
Dy.Already|This entry is already recorded. Remove it to enter again.|ही नोंद आधीच झाली आहे. पुन्हा भरण्यासाठी आधी काढा.|यह प्रविष्टि पहले से है. दोबारा भरने के लिए पहले हटाएँ.
Dy.NewMember|New member|नवीन सभासद|नया सदस्य
Dy.PhoneHint|If the mobile number matches a registered farmer, they see their milk in their own account.|मोबाईल नंबर नोंदणी केलेल्या शेतकऱ्याचा असेल तर त्यांना स्वतःच्या खात्यात दूध दिसेल.|मोबाइल नंबर पंजीकृत किसान का हो तो उन्हें अपने खाते में दूध दिखेगा.
Dy.Search|Code, name or mobile|कोड, नाव किंवा मोबाईल|कोड, नाम या मोबाइल
Dy.Registered|Registered farmer|नोंदणीकृत शेतकरी|पंजीकृत किसान
Dy.Inactive|Inactive|बंद|निष्क्रिय
Dy.Active|Active|चालू|सक्रिय
Dy.CodeUsed|This code belongs to another member.|हा कोड दुसऱ्या सभासदाचा आहे.|यह कोड दूसरे सदस्य का है.
Dy.Bank|Bank details|बँक तपशील|बैंक विवरण
Dy.Print|Print / PDF|प्रिंट / PDF|प्रिंट / PDF
Dy.MilkAmount|Milk amount|दुधाची रक्कम|दूध की राशि
Dy.Cuts|Deductions|कपात|कटौती
Dy.Paid|Paid|दिलेले पैसे|भुगतान
Dy.Balance|Balance|बाकी|बकाया
Dy.Opening|Previous balance|मागील बाकी|पिछला बकाया
Dy.Pay|Record payment to member|सभासदाला पैसे दिले|सदस्य को भुगतान
Dy.Mode|Mode|पद्धत|तरीका
Dy.Cash|Cash|रोख|नकद
Dy.Note|Note|टीप|टिप्पणी
Dy.Adjust|Advance, feed, deduction or bonus|उचल, पशुखाद्य, कपात किंवा बोनस|अग्रिम, पशु आहार, कटौती या बोनस
Dy.Kind|Type|प्रकार|प्रकार
Dy.AdjAdvance|Advance|उचल|अग्रिम
Dy.AdjFeed|Cattle feed|पशुखाद्य|पशु आहार
Dy.AdjDeduction|Other deduction|इतर कपात|अन्य कटौती
Dy.AdjBonus|Bonus|बोनस|बोनस
Dy.FeedItem|Item from stock|साठ्यातील वस्तू|स्टॉक की वस्तु
Dy.Qty|Quantity|प्रमाण|मात्रा
Dy.FeedHint|For feed, pick the item and quantity; leave amount 0 to use the stock price.|पशुखाद्यासाठी वस्तू व प्रमाण निवडा; रक्कम ० ठेवली तर साठ्याचा भाव लागेल.|पशु आहार के लिए वस्तु और मात्रा चुनें; राशि 0 रखने पर स्टॉक भाव लगेगा.
Dy.NoStock|Not enough stock.|साठा पुरेसा नाही.|स्टॉक पर्याप्त नहीं है.
Dy.Undo|Remove a wrong entry|चुकीची नोंद काढा|गलत प्रविष्टि हटाएँ
Dy.EditMember|Edit details|माहिती बदला|जानकारी बदलें
Dy.DeliverToday|Mark today's milk for all|आजचं सगळ्यांचं दूध नोंदवा|आज का सभी का दूध दर्ज करें
Dy.DeliverHint|Enter holidays first; they are kept.|सुट्टी असेल तर आधी भरा; ती तशीच राहते.|छुट्टी पहले भरें; वह बनी रहेगी.
Dy.NewCustomer|New customer|नवीन ग्राहक|नया ग्राहक
Dy.Address|Address|पत्ता|पता
Dy.DailyLitres|Daily litres|रोजचं लिटर|रोज़ का लीटर
Dy.MonthBill|This month's bill|महिन्याचं बिल|महीने का बिल
Dy.Holidays|Holidays|सुट्ट्या|छुट्टियाँ
Dy.Delivery|Milk for one day|एका दिवसाचं दूध|एक दिन का दूध
Dy.HolidayHint|Enter 0 litres for a holiday.|सुट्टीसाठी ० लिटर भरा.|छुट्टी के लिए 0 लीटर भरें.
Dy.Received|Money received|पैसे जमा|राशि प्राप्त
Dy.SaleUnion|Sent to union|संघाला दूध|संघ को दूध
Dy.SaleProduct|Dairy products|दुग्धपदार्थ|दुग्ध उत्पाद
Dy.SaleOther|Other sale|इतर विक्री|अन्य बिक्री
Dy.Item|Item|वस्तू|वस्तु
Dy.NewItem|New item|नवीन वस्तू|नई वस्तु
Dy.Unit|Unit|एकक|इकाई
Dy.MinQty|Alert below|इतक्याखाली इशारा|इससे कम पर चेतावनी
Dy.Price|Price per unit|प्रति एकक भाव|प्रति इकाई भाव
Dy.MoveHint|+ in, - out|+ आवक, - जावक|+ आवक, - जावक
Dy.RateHint|Rate at the base fat and SNF, and the amount added or removed for every 0.1 above or below.|बेस फॅट-SNF चा दर आणि प्रत्येक ०.१ वाढ/घटीसाठी पैसे भरा.|बेस फैट-SNF का दर और हर 0.1 बढ़त/घटत की राशि भरें.
Dy.From|Applies from|लागू तारीख|लागू तारीख
Dy.BaseFat|Base fat|बेस फॅट|बेस फैट
Dy.BaseSnf|Base SNF|बेस SNF|बेस SNF
Dy.BaseRate|Base rate (₹)|बेस दर (₹)|बेस दर (₹)
Dy.FatStep|Per 0.1 fat (₹)|प्रति ०.१ फॅट (₹)|प्रति 0.1 फैट (₹)
Dy.SnfStep|Per 0.1 SNF (₹)|प्रति ०.१ SNF (₹)|प्रति 0.1 SNF (₹)
Dy.Chart|Show chart|तक्ता पाहा|तालिका देखें
Dy.MilkCost|Milk purchase|दूध खरेदी|दूध खरीद
Dy.Income|Sales income|विक्री उत्पन्न|बिक्री आय
Dy.Margin|Difference (before expenses)|फरक (खर्चापूर्वी)|अंतर (खर्च से पहले)
Dy.Bills|Member bills|सभासद बिले|सदस्य बिल
Dy.Daily|Daily collection|दैनिक संकलन|दैनिक संकलन
Dy.Message|Message|संदेश|संदेश
Dy.MessageHint|Choose nobody to send to all. Registered farmers get it in the app with sound; others can be sent by WhatsApp after you press Send.|कोणी निवडलं नाही तर सर्वांना जाईल. नोंदणीकृत शेतकऱ्यांना ॲपमध्ये आवाजासह मिळेल; इतरांना पाठवा दाबल्यानंतर WhatsApp ने पाठवता येईल.|किसी को न चुनें तो सभी को जाएगा. पंजीकृत किसानों को ऐप में आवाज़ के साथ मिलेगा; बाकी को भेजें दबाने के बाद WhatsApp से भेज सकते हैं.
Dy.AllMembers|Select all|सर्व निवडा|सभी चुनें
Dy.Send|Send|पाठवा|भेजें
Dy.SentCount|Sent in the app to registered farmers|ॲपमध्ये संदेश मिळालेले नोंदणीकृत शेतकरी|ऐप में संदेश पाने वाले पंजीकृत किसान
Dy.DairyName|Dairy name|डेअरीचं नाव|डेयरी का नाम
Dy.Cycle|Payment cycle (days)|बिल कालावधी (दिवस)|भुगतान अवधि (दिन)
Dy.NotLinked|No dairy has added your mobile number yet. Ask your dairy to add the number you registered with.|अजून कोणत्याही डेअरीने तुमचा मोबाईल नंबर जोडलेला नाही. नोंदणीचा नंबर डेअरीला द्या.|अभी किसी डेयरी ने आपका मोबाइल नंबर नहीं जोड़ा है. पंजीकरण वाला नंबर डेयरी को दें.
Dy.NotifyMilk|Milk recorded at the dairy|डेअरीत दूध नोंद झाली|डेयरी में दूध दर्ज हुआ
Dy.NotifyAccount|Dairy account entry|डेअरी खात्यात नोंद|डेयरी खाते में प्रविष्टि
Dy.NotifyPaid|Dairy payment|डेअरीकडून पैसे|डेयरी से भुगतान
Dy.NotifyMessage|Message from your dairy|डेअरीचा संदेश|डेयरी का संदेश
Sub.DairyAbout|Everything a milk dairy needs, on your phone.|दूध डेअरीला लागणारं सगळं, तुमच्या फोनवर.|दूध डेयरी की हर ज़रूरत, आपके फ़ोन पर.
Sub.Dairy1|Milk collection with fat and SNF rates|फॅट-SNF दराने दूध संकलन|फैट-SNF दर से दूध संकलन
Sub.Dairy2|Member bills, advances, feed and payments|सभासद बिले, उचल, पशुखाद्य आणि पैसे|सदस्य बिल, अग्रिम, पशु आहार और भुगतान
Sub.Dairy3|Daily milk customers and monthly bills|रोजचे ग्राहक आणि महिन्याचं बिल|रोज़ के ग्राहक और मासिक बिल
Sub.Dairy4|Sales and feed stock|विक्री आणि पशुखाद्य साठा|बिक्री और पशु आहार स्टॉक
Sub.Dairy5|Reports, Excel and print|अहवाल, Excel आणि प्रिंट|रिपोर्ट, Excel और प्रिंट
Sub.Dairy6|Messages to members|सभासदांना संदेश|सदस्यों को संदेश
Chat.D1|How can I improve milk fat and SNF?|दुधाचं फॅट आणि SNF कसं वाढवावं?|दूध का फैट और SNF कैसे बढ़ाएँ?
Chat.D2|How to keep milk fresh until collection?|संकलनापर्यंत दूध ताजं कसं ठेवावं?|संकलन तक दूध ताज़ा कैसे रखें?
Chat.D3|How should I plan cattle feed stock?|पशुखाद्य साठ्याचं नियोजन कसं करावं?|पशु आहार स्टॉक की योजना कैसे बनाएँ?
Help.DQ1|How do I start?|सुरुवात कशी करायची?|शुरुआत कैसे करें?
Help.DA1|Fill Dairy details, then the Rate chart, then add Members. After that, collection is ready.|डेअरी माहिती भरा, मग दर तक्ता, मग सभासद जोडा. त्यानंतर संकलन सुरू करा.|डेयरी जानकारी भरें, फिर दर तालिका, फिर सदस्य जोड़ें. उसके बाद संकलन शुरू करें.
Help.DQ2|How do I record milk quickly?|दूध झटपट कसं नोंदवायचं?|दूध जल्दी कैसे दर्ज करें?
Help.DA2|In Milk collection type the member code, litres and fat, then press Enter. The rate and amount are worked out.|दूध संकलनात कोड, लिटर आणि फॅट टाकून Enter दाबा. दर आणि रक्कम आपोआप येते.|दूध संकलन में कोड, लीटर और फैट भरकर Enter दबाएँ. दर और राशि अपने आप आती है.
Help.DQ3|What if I entered it wrong?|चुकीची नोंद झाली तर?|गलत प्रविष्टि हो जाए तो?
Help.DA3|Remove it with ✕ and enter it again.|✕ ने काढा आणि पुन्हा भरा.|✕ से हटाएँ और फिर भरें.
Help.DQ4|How is a member's bill made?|सभासदाचं बिल कसं तयार होतं?|सदस्य का बिल कैसे बनता है?
Help.DA4|Previous balance + milk + bonus - advance, feed and deductions - money paid. Open the member or Bills & reports and print.|मागील बाकी + दूध + बोनस - उचल, पशुखाद्य व कपात - दिलेले पैसे. सभासद किंवा बिले व अहवाल उघडून प्रिंट करा.|पिछला बकाया + दूध + बोनस - अग्रिम, पशु आहार व कटौती - भुगतान. सदस्य या बिल और रिपोर्ट खोलकर प्रिंट करें.
Help.DQ5|Can a farmer see this?|शेतकऱ्याला हे दिसतं का?|क्या किसान यह देख सकता है?
Help.DA5|Yes, if they registered with the same mobile number. They see only their own milk at your dairy.|हो, त्यांनी त्याच मोबाईल नंबरने नोंदणी केली असेल तर. त्यांना फक्त स्वतःचं दूध दिसतं.|हाँ, यदि उन्होंने उसी नंबर से पंजीकरण किया हो. उन्हें केवल अपना दूध दिखता है.
Help.DQ6|Can another dairy see my records?|दुसऱ्या डेअरीला माझ्या नोंदी दिसतात का?|क्या दूसरी डेयरी मेरे रिकॉर्ड देख सकती है?
Help.DA6|No. Each dairy sees only its own records, even when a farmer gives milk to several dairies.|नाही. शेतकरी अनेक डेअरींना दूध देत असला तरी प्रत्येक डेअरीला फक्त स्वतःच्या नोंदी दिसतात.|नहीं. किसान कई डेयरी को दूध दे तब भी हर डेयरी केवल अपने रिकॉर्ड देखती है.
Help.FDQ|Where do I see my dairy milk?|डेअरीतलं माझं दूध कुठे दिसेल?|डेयरी का मेरा दूध कहाँ दिखेगा?
Help.FDA|Open My dairy milk. Every dairy that added your registered mobile number appears there, each with its own account.|"माझं डेअरी दूध" उघडा. तुमचा नंबर जोडलेली प्रत्येक डेअरी वेगळ्या खात्यासह तिथे दिसेल.|"मेरा डेयरी दूध" खोलें. आपका नंबर जोड़ने वाली हर डेयरी अपने खाते के साथ वहाँ दिखेगी.
Chat.V2|How much do farmers owe me?|शेतकऱ्यांकडे माझे किती बाकी आहेत?|किसानों पर मेरा कितना बाकी है?
Chat.V3|How much did I earn this month?|या महिन्यात माझी किती कमाई झाली?|इस महीने मेरी कितनी कमाई हुई?
Chat.V4|Which medicines are running out?|कोणती औषधे संपत आली आहेत?|कौन-सी दवाएँ खत्म हो रही हैं?
Chat.VNote|Answers about your visits, dues, bills and stock come from your records. Other answers are AI suggestions; do not rely on them for drug doses.|भेटी, बाकी, बिले आणि साठ्याची उत्तरे तुमच्या नोंदींतून येतात. इतर उत्तरे एआय सूचना आहेत; औषधाच्या मात्रेसाठी त्यांवर अवलंबून राहू नका.|विज़िट, बकाया, बिल और स्टॉक के जवाब आपके रिकॉर्ड से आते हैं. बाकी जवाब एआई सुझाव हैं; दवा की मात्रा के लिए उन पर निर्भर न रहें.
Error|Error|त्रुटी|त्रुटि
Offer|Offer|ऑफर|ऑफ़र
Pay|Pay|पेमेंट|भुगतान
Qb.Title|Quick bill|झटपट बिल|झटपट बिल
Qb.Full|Full bill form|सविस्तर बिल|विस्तृत बिल
Qb.Next|Next quick bill|पुढचं झटपट बिल|अगला झटपट बिल
Qb.PaidAll|Fully paid|पूर्ण पैसे|पूरा भुगतान
Qb.Credit|Udhari|उधारी|उधार
Qb.Save|Save bill|बिल जतन करा|बिल सहेजें
Qb.Clear|Clear|पुसा|मिटाएँ
Qb.FindCustomer|Find customer by name or mobile|नाव किंवा मोबाईलने ग्राहक शोधा|नाम या मोबाइल से ग्राहक खोजें
Qb.NewCustomer|New customer — type the name below|नवीन ग्राहक — खाली नाव लिहा|नया ग्राहक — नीचे नाम लिखें
Qb.OldDue|Previous balance|मागची बाकी|पिछली बाकी
Field.FarmerPhone|Mobile number|मोबाईल नंबर|मोबाइल नंबर
Stk.Edit|Change|बदला|बदलें
Stk.Now|Stock now|आत्ताचा साठा|अभी का स्टॉक
Stk.Why|Reason|कारण|कारण
Stk.Camera|Take a photo (optional)|कॅमेऱ्याने फोटो काढा (ऐच्छिक)|कैमरे से फोटो लें (वैकल्पिक)
Stk.Gallery|Or choose a photo|किंवा फोटो निवडा|या फोटो चुनें
Stk.Log|Stock history|साठ्याची नोंद|स्टॉक का इतिहास
Stk.R.Manual|Changed by hand|हाताने बदल|हाथ से बदलाव
Stk.R.Purchase|Purchase|खरेदी|खरीद
Stk.R.Bill|Used on a bill|बिलात वापरले|बिल में उपयोग
Stk.R.BillDeleted|Bill removed|बिल काढले|बिल हटाया
Stk.R.PurchaseDeleted|Purchase removed|खरेदी काढली|खरीद हटाई
Khata.About|Who owes you and whom you owe, all in one book. Tap a name to see every entry.|कोणाकडून येणे आणि कोणाला देणे — सगळं एका वहीत. नावावर टॅप करून सर्व नोंदी पाहा.|किससे लेना और किसे देना — सब एक बही में. नाम पर टैप करके सारी प्रविष्टियाँ देखें.
Sub.VetTitle|Plan for veterinary doctors|पशुवैद्य डॉक्टरांसाठी प्लॅन|पशु चिकित्सक के लिए प्लान
Sub.VetAbout|Made for your practice: bills, medicine stock, visits and farmer accounts.|तुमच्या दवाखान्यासाठी: बिले, औषध साठा, भेटी आणि शेतकऱ्यांचे हिशोब.|आपके दवाखाने के लिए: बिल, दवा स्टॉक, विज़िट और किसानों के हिसाब.
Sub.Vet1|Quick and full bills, print and WhatsApp|झटपट आणि सविस्तर बिल, प्रिंट आणि व्हॉट्सॲप|झटपट और विस्तृत बिल, प्रिंट और व्हाट्सऐप
Sub.Vet2|Medicine stock, purchases and expiry|औषध साठा, खरेदी आणि मुदत|दवा स्टॉक, खरीद और एक्सपायरी
Sub.Vet3|Visit requests from farmers, with photos|शेतकऱ्यांच्या भेट विनंत्या, फोटोंसह|किसानों के विज़िट अनुरोध, फोटो सहित
Sub.Vet4|Udhari, dues and payment receipts|उधारी, बाकी आणि पैशांच्या पावत्या|उधार, बकाया और भुगतान रसीदें
Sub.Vet5|Treatment history of every animal|प्रत्येक जनावराचा उपचार इतिहास|हर पशु का इलाज इतिहास
Sub.Vet6|Next dose reminders and artificial insemination|पुढच्या डोसची आठवण आणि कृत्रिम रेतन|अगली खुराक की याद और कृत्रिम गर्भाधान
Sub.Vet7|Monthly report|मासिक अहवाल|मासिक रिपोर्ट
Sub.Vet8|Your card in the farmers' doctor list|शेतकऱ्यांच्या डॉक्टर यादीत तुमचं कार्ड|किसानों की डॉक्टर सूची में आपका कार्ड
Help.VQ1|How do I make a quick bill?|झटपट बिल कसं करायचं?|झटपट बिल कैसे बनाएँ?
Help.VA1|Open Quick bill, find the farmer by name or mobile, choose the illness and medicines, then save.|झटपट बिल उघडा, नाव किंवा मोबाईलने शेतकरी शोधा, आजार आणि औषधं निवडा आणि जतन करा.|झटपट बिल खोलें, नाम या मोबाइल से किसान खोजें, बीमारी और दवाएँ चुनें और सहेजें.
Help.VQ2|How do I correct the medicine stock?|औषधाचा साठा कसा दुरुस्त करायचा?|दवा का स्टॉक कैसे सुधारें?
Help.VA2|In Medicine stock press Change next to the medicine, enter what is really there and a reason. Every change is kept in the history.|औषध साठ्यात औषधासमोरचं "बदला" दाबा, खरा साठा आणि कारण लिहा. प्रत्येक बदल नोंदीत राहतो.|दवा स्टॉक में दवा के सामने "बदलें" दबाएँ, असली स्टॉक और कारण लिखें. हर बदलाव इतिहास में रहता है.
Help.VQ3|A farmer says they paid me. What do I do?|शेतकरी म्हणतो पैसे दिले. काय करायचं?|किसान कहता है पैसे दिए. क्या करें?
Help.VA3|Open Payment receipts and press Money received or Not received. The balance changes only after you confirm.|"पैशांच्या पावत्या" उघडा आणि "पैसे मिळाले" किंवा "मिळाले नाहीत" दाबा. तुम्ही खात्री केल्यावरच बाकी बदलते.|"भुगतान रसीदें" खोलें और "पैसे मिले" या "नहीं मिले" दबाएँ. आपकी पुष्टि के बाद ही बाकी बदलती है.
Help.VQ4|Where are visit requests?|भेटीच्या विनंत्या कुठे आहेत?|विज़िट के अनुरोध कहाँ हैं?
Help.VA4|In Visit requests. Accept or refuse, and make the bill from the same request.|"भेट विनंत्या" मध्ये. स्वीकारा किंवा नाकारा, आणि त्याच विनंतीवरून बिल करा.|"विज़िट अनुरोध" में. स्वीकार या अस्वीकार करें, और उसी से बिल बनाएँ.
Help.VQ5|How do farmers find me?|शेतकरी मला कसे शोधतात?|किसान मुझे कैसे खोजते हैं?
Help.VA5|Fill your doctor profile. After the administrator approves it, farmers of your taluka or village can see it.|तुमची डॉक्टर प्रोफाईल भरा. प्रशासकाच्या मंजुरीनंतर तुमच्या तालुक्यातील किंवा गावातील शेतकऱ्यांना दिसेल.|अपनी डॉक्टर प्रोफ़ाइल भरें. प्रशासक की मंज़ूरी के बाद आपके तालुका या गाँव के किसान देख सकेंगे.
Help.VQ6|How do I remember the next dose?|पुढचा डोस कसा लक्षात ठेवायचा?|अगली खुराक कैसे याद रखें?
Help.VA6|Enter the next date on the full bill. You and the farmer are reminded.|सविस्तर बिलात पुढची तारीख भरा. तुम्हाला आणि शेतकऱ्याला आठवण दिली जाईल.|विस्तृत बिल में अगली तारीख भरें. आपको और किसान को याद दिलाया जाएगा.
Help.VQ7|Can I bill without internet?|इंटरनेटशिवाय बिल करता येईल का?|क्या बिना इंटरनेट बिल बना सकते हैं?
Help.VA7|The full bill form keeps a draft on your phone. Save it when the internet is back.|सविस्तर बिलाचा कच्चा मसुदा फोनवर राहतो. नेट आल्यावर जतन करा.|विस्तृत बिल का मसौदा फ़ोन पर रहता है. नेट आने पर सहेजें.
Help.VQ8|Who can see my records?|माझ्या नोंदी कोण पाहू शकतं?|मेरे रिकॉर्ड कौन देख सकता है?
Help.VA8|Only you. A farmer sees just the bills and payments made for them.|फक्त तुम्ही. शेतकऱ्याला फक्त त्याची बिले आणि पैसे दिसतात.|केवल आप. किसान को सिर्फ़ अपने बिल और भुगतान दिखते हैं.
Help.AQ1|How do I choose which menus a user sees?|वापरकर्त्याला कोणते मेनू दिसतील हे कसं ठरवायचं?|उपयोगकर्ता को कौन-से मेनू दिखें, कैसे तय करें?
Help.AA1|Users → Menus, tick what they should see and save.|वापरकर्ते → मेनू, हवे ते निवडा आणि जतन करा.|उपयोगकर्ता → मेनू, ज़रूरी चुनें और सहेजें.
Help.AQ2|How do I approve a veterinary doctor?|पशुवैद्य डॉक्टरला मंजुरी कशी द्यायची?|पशु चिकित्सक को मंज़ूरी कैसे दें?
Help.AA2|Open Verify, check the registration number and press Approve.|"पडताळणी" उघडा, नोंदणी क्रमांक तपासा आणि "मंजूर करा" दाबा.|"सत्यापन" खोलें, पंजीकरण नंबर जाँचें और "मंज़ूर करें" दबाएँ.
Help.AQ3|How do I give a user a paid plan?|वापरकर्त्याला सशुल्क प्लॅन कसा द्यायचा?|उपयोगकर्ता को सशुल्क प्लान कैसे दें?
Help.AA3|In Users choose the plan next to the name and press the button.|"वापरकर्ते" मध्ये नावासमोर प्लॅन निवडा आणि बटण दाबा.|"उपयोगकर्ता" में नाम के सामने प्लान चुनें और बटन दबाएँ.
Help.AQ4|How do I change what a role may do?|भूमिकेच्या परवानग्या कशा बदलायच्या?|भूमिका की अनुमतियाँ कैसे बदलें?
Help.AA4|Roles → Permissions. It applies after the users sign in again.|भूमिका → परवानग्या. वापरकर्ते पुन्हा लॉगिन केल्यावर लागू होते.|भूमिकाएँ → अनुमतियाँ. उपयोगकर्ता के दोबारा लॉगिन पर लागू होता है.
Ui.AddFirst|The list is empty — tap here to add one first|यादी रिकामी आहे — आधी इथे टॅप करून माहिती जोडा|सूची खाली है — पहले यहाँ टैप करके जानकारी जोड़ें
Plot|Choose a plot|प्लॉट निवडा|प्लॉट चुनें
Enter a commodity and a positive price.|Enter a commodity and a positive price.|शेतमाल आणि योग्य भाव भरा.|फ़सल और सही भाव भरें.
Payment could not be verified.|Payment could not be verified.|पेमेंटची पडताळणी होऊ शकली नाही.|भुगतान का सत्यापन नहीं हो सका.
Code 3-30 letters/digits, percent 1-100, uses 1-100000, days 1-730.|Code 3-30 letters/digits, percent 1-100, uses 1-100000, days 1-730.|कोड 3-30 अक्षरे/अंक, टक्के 1-100, वापर 1-100000, दिवस 1-730.|कोड 3-30 अक्षर/अंक, प्रतिशत 1-100, उपयोग 1-100000, दिन 1-730.
Regulated products (e.g. pesticides) can only be listed by a verified shop with a licence number|Regulated products (e.g. pesticides) can only be listed by a verified shop with a licence number|कीटकनाशकांसारखी नियंत्रित उत्पादने फक्त परवाना क्रमांक असलेले पडताळलेले दुकानच टाकू शकते|कीटनाशक जैसे नियंत्रित उत्पाद केवल लाइसेंस नंबर वाली सत्यापित दुकान ही डाल सकती है
Field.WorkerId|Worker|कामगार|मज़दूर
Field.CropId|Crop|पीक|फ़सल
Field.PlotId|Plot|प्लॉट|प्लॉट
Upi.Id|Your UPI ID (a QR code appears on bills)|तुमचा UPI ID (बिलावर QR कोड येईल)|आपकी UPI ID (बिल पर QR कोड आएगा)
Upi.Scan|Scan and pay|स्कॅन करून पैसे द्या|स्कैन करके भुगतान करें
Upi.Open|Pay with a UPI app|UPI ॲपने पैसे द्या|UPI ऐप से भुगतान करें
Upi.Hint|Money goes straight to the doctor. The app cannot see it: record the payment afterwards and the doctor confirms it.|पैसे थेट डॉक्टरांना जातात. ॲपला ते दिसत नाहीत: पैसे दिल्यावर नोंद करा, डॉक्टर खात्री करतील.|पैसे सीधे डॉक्टर को जाते हैं. ऐप इन्हें नहीं देख सकता: भुगतान के बाद दर्ज करें, डॉक्टर पुष्टि करेंगे.
Rem.Title|Village vaccination reminder|गावभर लसीकरण आठवण|गाँव भर टीकाकरण याद
Rem.Show|Show farmers|शेतकरी दाखवा|किसान दिखाएँ
Rem.Count|{0} farmers in this village, {1} of them use the app|या गावात {0} शेतकरी, त्यातले {1} ॲप वापरतात|इस गाँव में {0} किसान, उनमें से {1} ऐप इस्तेमाल करते हैं
Rem.Vaccine|Vaccine / for which disease|लस / कोणत्या आजाराची|टीका / किस बीमारी का
Rem.Message|Extra message|आणखी संदेश|अतिरिक्त संदेश
Rem.MessageHint|e.g. 9 am at the panchayat office|उदा. सकाळी ९ वाजता, ग्रामपंचायतीजवळ|जैसे सुबह 9 बजे, पंचायत के पास
Rem.Send|Send reminder to app users|ॲप वापरणाऱ्यांना आठवण पाठवा|ऐप उपयोगकर्ताओं को याद भेजें
Rem.Sent|Reminder sent to {0} farmers in the app. Anyone already reminded was not disturbed again.|ॲपमधील {0} शेतकऱ्यांना आठवण पाठवली. आधी पाठवलेल्यांना पुन्हा पाठवली नाही.|ऐप के {0} किसानों को याद भेजी. जिन्हें पहले भेजी थी उन्हें दोबारा नहीं.
Rem.NoApp|For farmers without the app, press WhatsApp or SMS and send it from your own phone.|ॲप नसलेल्यांसाठी WhatsApp किंवा SMS दाबा आणि तुमच्या फोनवरून पाठवा.|बिना ऐप वालों के लिए WhatsApp या SMS दबाएँ और अपने फ़ोन से भेजें.
Rem.Prepare|Prepare WhatsApp / SMS|WhatsApp / SMS तयार करा|WhatsApp / SMS तैयार करें
Rem.HasApp|Uses the app|ॲप वापरतात|ऐप उपयोगकर्ता
Rem.NoVillage|No village yet. Write the farmer's village and mobile number on the bill.|अजून गाव नाही. बिलावर शेतकऱ्याचं गाव आणि मोबाईल नंबर लिहा.|अभी कोई गाँव नहीं. बिल पर किसान का गाँव और मोबाइल नंबर लिखें.
Rem.Fill|Choose the village, write the vaccine and a date from today.|गाव निवडा, लस आणि आजपासूनची तारीख भरा.|गाँव चुनें, टीका और आज से आगे की तारीख भरें.
Rem.NotVerified|App reminders can be sent after the administrator approves your profile. WhatsApp and SMS work now.|प्रशासकाने प्रोफाईल मंजूर केल्यावर ॲपमधून आठवण पाठवता येईल. WhatsApp आणि SMS आत्ताही चालतात.|प्रशासक की मंज़ूरी के बाद ऐप से याद भेज सकेंगे. WhatsApp और SMS अभी चलते हैं.
Rem.V.Fmd|Foot and mouth disease (FMD)|लाळ खुरकूत (FMD)|खुरपका-मुँहपका (FMD)
Rem.V.Hs|Haemorrhagic septicaemia (HS)|घटसर्प (HS)|गलघोंटू (HS)
Rem.V.Bq|Black quarter (BQ)|फऱ्या (BQ)|लंगड़ा बुखार (BQ)
Rem.V.Lsd|Lumpy skin disease|लम्पी|लम्पी
Auth.PhoneOrEmail|Mobile number or email|मोबाईल नंबर किंवा ईमेल|मोबाइल नंबर या ईमेल
Auth.PhoneUsed|An account with this mobile number already exists. Please log in.|या मोबाईल नंबरचं खातं आधीच आहे. लॉगिन करा.|इस मोबाइल नंबर का खाता पहले से है. लॉगिन करें.
Auth.EmailOptional|Email (optional)|ईमेल (ऐच्छिक)|ईमेल (वैकल्पिक)
Auth.PhoneShort|Enter a 10 digit mobile number, or give an email.|१० अंकी मोबाईल नंबर भरा, किंवा ईमेल द्या.|10 अंकों का मोबाइल नंबर भरें, या ईमेल दें.
Me.Title|My profile|माझी प्रोफाईल|मेरी प्रोफ़ाइल
Me.Plan|Plan|प्लॅन|प्लान
Me.Since|Member since|खातं उघडल्याची तारीख|खाता खुलने की तारीख
Me.Privacy|My data and privacy|माझा डेटा आणि गोपनीयता|मेरा डेटा और गोपनीयता
Adm.Schemes|Government schemes|सरकारी योजना|सरकारी योजनाएँ
Sch.Fetch|Bring new ones now|आत्ता नवीन आणा|अभी नए लाएँ
Sch.Manual|Add by hand|स्वतः जोडा|खुद जोड़ें
Sch.Added|{0} new entries are waiting for you.|{0} नवीन नोंदी तपासायला आल्या.|{0} नई प्रविष्टियाँ जाँच के लिए आईं.
Sch.SentTo|Sent to {0} farmers. It reaches their phones within a few minutes (not at night).|{0} शेतकऱ्यांना पाठवली. काही मिनिटांत त्यांच्या फोनवर पोहोचेल (रात्री नाही).|{0} किसानों को भेजी. कुछ मिनटों में उनके फ़ोन पर पहुँचेगी (रात में नहीं).
Sch.Check|These come from official government news by keyword, so not every entry is a scheme. Open the source, correct the title, and send only what helps farmers. Nothing is sent until you press send.|या नोंदी अधिकृत सरकारी बातम्यांमधून शब्दांवरून निवडल्या आहेत, त्यामुळे प्रत्येक नोंद योजना नसते. मूळ बातमी उघडून वाचा, शीर्षक मराठीत लिहा आणि उपयोगी तेच पाठवा. तुम्ही पाठवल्याशिवाय काहीही जात नाही.|ये आधिकारिक सरकारी समाचारों से शब्दों के आधार पर चुनी गई हैं, इसलिए हर प्रविष्टि योजना नहीं होती. मूल समाचार पढ़ें, शीर्षक सुधारें और काम की ही भेजें. आपके भेजे बिना कुछ नहीं जाता.
Sch.Waiting|Waiting for your check|तपासायच्या बाकी|जाँच के लिए बाकी
Sch.Source|Open the official page|मूळ सरकारी पान उघडा|मूल सरकारी पेज खोलें
Sch.Title|Title farmers will see|शेतकऱ्यांना दिसणारं शीर्षक|किसानों को दिखने वाला शीर्षक
Sch.Info|Short information (optional)|थोडक्यात माहिती (ऐच्छिक)|संक्षिप्त जानकारी (वैकल्पिक)
Sch.LastDate|Last date to apply (optional)|अर्जाची शेवटची तारीख (ऐच्छिक)|आवेदन की अंतिम तारीख (वैकल्पिक)
Sch.District|District (empty = everyone)|जिल्हा (रिकामा = सर्वांना)|ज़िला (खाली = सभी)
Sch.Send|Checked — send to farmers|तपासली — शेतकऱ्यांना पाठवा|जाँच ली — किसानों को भेजें
Sch.Remove|Not useful, remove|उपयोगी नाही, काढा|काम की नहीं, हटाएँ
Sch.Done|Already sent|पाठवलेल्या|भेजी गई
Sch.Count|{0} farmers|{0} शेतकरी|{0} किसान
Sch.NoFeed|The government site could not be reached. Please try again later.|सरकारी साइटशी संपर्क झाला नाही. थोड्या वेळाने पुन्हा प्रयत्न करा.|सरकारी साइट से संपर्क नहीं हुआ. थोड़ी देर बाद फिर कोशिश करें.
Push.SoundOn|Sound: on|आवाज: चालू|आवाज़: चालू
Push.SoundOff|Sound: off|आवाज: बंद|आवाज़: बंद
Push.SoundTest|Play sound|आवाज ऐका|आवाज़ सुनें
Push.SoundHelp|While the app is open it chimes for each new notification (tap the page once first). When the app is closed the phone plays its own sound: if it is silent, allow sound for Chrome or KrushiMitra in the phone’s notification settings and check silent / Do Not Disturb.|ॲप उघडं असताना प्रत्येक नवीन सूचनेला आवाज येतो (आधी पानावर एकदा टॅप करा). ॲप बंद असताना फोनचा स्वतःचा आवाज येतो: आवाज येत नसेल तर फोनच्या नोटिफिकेशन सेटिंगमध्ये Chrome किंवा कृषिमित्रचा आवाज चालू करा आणि सायलेंट / Do Not Disturb तपासा.|ऐप खुला होने पर हर नई सूचना पर आवाज़ आती है (पहले पेज पर एक बार टैप करें). ऐप बंद होने पर फोन की अपनी आवाज़ बजती है: आवाज़ न आए तो फोन की नोटिफिकेशन सेटिंग में Chrome या कृषिमित्र की आवाज़ चालू करें और साइलेंट / Do Not Disturb जाँचें.
Push.PlanOn|Your plan is active|तुमचा प्लॅन चालू झाला|आपका प्लान चालू हो गया
Push.VetApproved|Your doctor profile is approved|तुमची डॉक्टर प्रोफाईल मंजूर झाली|आपकी डॉक्टर प्रोफाइल मंज़ूर हो गई
Push.Reply|New reply to your question|तुमच्या प्रश्नाला नवीन उत्तर|आपके प्रश्न का नया उत्तर
Push.Ticket|New support request|नवीन मदत विनंती|नया सहायता अनुरोध
Push.Signup|New user registered|नवीन वापरकर्त्याने नोंदणी केली|नए उपयोगकर्ता ने पंजीकरण किया
Msg.Title|Message to farmers|शेतकऱ्यांना संदेश|किसानों को संदेश
Msg.Head|Heading|मथळा|शीर्षक
Msg.Body|Message|संदेश|संदेश
Msg.Send|Send to all farmers|सर्व शेतकऱ्यांना पाठवा|सभी किसानों को भेजें
Msg.Done|Sent to {0} farmers. It reaches their phones within a few minutes (not at night).|{0} शेतकऱ्यांना पाठवला. काही मिनिटांत त्यांच्या फोनवर पोहोचेल (रात्री नाही).|{0} किसानों को भेजा. कुछ मिनटों में उनके फ़ोन पर पहुँचेगा (रात में नहीं).
Ai.Keys|AI and API keys|AI आणि API की|AI और API कुंजी
Ai.Note|The key is stored encrypted and is never shown again. Leave the box empty to keep the saved key.|की एन्क्रिप्ट करून साठवली जाते आणि पुन्हा दाखवली जात नाही. आधीची की ठेवायची असेल तर रकाना रिकामा ठेवा.|कुंजी एन्क्रिप्ट करके रखी जाती है और दोबारा नहीं दिखाई जाती. पुरानी कुंजी रखने के लिए खाना खाली छोड़ें.
Ai.Service|Service|सेवा|सेवा
Ai.Model|Model name|मॉडेलचं नाव|मॉडल का नाम
Ai.Url|Server address (not needed for Gemini)|सर्व्हरचा पत्ता (Gemini साठी नको)|सर्वर का पता (Gemini के लिए नहीं)
Ai.Key|API key|API की|API कुंजी
Ai.Saved|saved|साठवलेली|सहेजी गई
Ai.Save|Save key|की साठवा|कुंजी सहेजें
Ai.Test|Test the AI|AI तपासून पहा|AI जाँचें
Ai.Remove|Remove key|की काढा|कुंजी हटाएँ
Ai.Market|Mandi prices key (data.gov.in)|बाजारभाव की (data.gov.in)|मंडी भाव कुंजी (data.gov.in)
Ai.Invalid|Please check the model name, server address and key.|मॉडेलचं नाव, सर्व्हरचा पत्ता आणि की तपासा.|मॉडल का नाम, सर्वर का पता और कुंजी जाँचें.
Ai.None|No AI key has been added yet.|अजून AI की टाकलेली नाही.|अभी AI कुंजी नहीं डाली गई.
Ai.Works|The AI answered. The key works.|AI ने उत्तर दिलं. की चालते आहे.|AI ने उत्तर दिया. कुंजी काम कर रही है.
Ai.Failed|The AI did not answer:|AI कडून उत्तर आलं नाही:|AI से उत्तर नहीं आया:
Ai.Status|Current status. Keys can be added here:|सध्याची स्थिती. की इथे टाका:|वर्तमान स्थिति. कुंजी यहाँ डालें:
Plan.New|New plan|नवीन प्लॅन|नया प्लान
Plan.Edit|Change plan|प्लॅन बदला|प्लान बदलें
Plan.Name|Plan name|प्लॅनचं नाव|प्लान का नाम
Plan.Code|Short code (English, cannot be changed later)|छोटा कोड (इंग्रजी, नंतर बदलत नाही)|छोटा कोड (अंग्रेज़ी, बाद में नहीं बदलता)
Plan.For|For whom|कोणासाठी|किसके लिए
Plan.Price|Price ₹|किंमत ₹|कीमत ₹
Plan.Days|Valid for (days)|किती दिवस चालेल|कितने दिन चलेगा
Plan.Grace|Extra days after expiry|मुदतीनंतरचे जादा दिवस|अवधि के बाद अतिरिक्त दिन
Plan.Ai|AI questions a month|महिन्याचे AI प्रश्न|महीने के AI प्रश्न
Plan.Active|On sale|विक्रीसाठी चालू|बिक्री के लिए चालू
Plan.Off|Stopped|बंद|बंद
Plan.Save|Save plan|प्लॅन साठवा|प्लान सहेजें
Plan.CodeUsed|Another plan already has this code.|हा कोड दुसऱ्या प्लॅनचा आहे.|यह कोड दूसरे प्लान का है.
Plan.FreeFixed|The free plan must stay free and on.|मोफत प्लॅन मोफत आणि चालूच राहायला हवा.|मुफ़्त प्लान मुफ़्त और चालू ही रहना चाहिए.
Plan.Note|A change applies at once to everyone already on that plan.|बदल त्या प्लॅनवर असलेल्या सर्वांना लगेच लागू होतो.|बदलाव उस प्लान वाले सभी पर तुरंत लागू होता है.
'@

function Esc($s) { [System.Security.SecurityElement]::Escape($s).Replace('&apos;', "'") }
$langs = [ordered]@{ 'SharedResource.resx' = 1; 'SharedResource.mr.resx' = 2; 'SharedResource.hi.resx' = 3 }
foreach ($file in $langs.Keys) {
  $sb = New-Object System.Text.StringBuilder
  [void]$sb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
  [void]$sb.AppendLine('<root>')
  [void]$sb.AppendLine('  <resheader name="resmimetype"><value>text/microsoft-resx</value></resheader><resheader name="version"><value>2.0</value></resheader>')
  [void]$sb.AppendLine('  <resheader name="reader"><value>System.Resources.ResXResourceReader, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>')
  [void]$sb.AppendLine('  <resheader name="writer"><value>System.Resources.ResXResourceWriter, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>')
  foreach ($line in ($rows -split "`r?`n")) {
    if (-not $line.Trim()) { continue }
    $p = $line.Split('|'); if ($p.Count -ne 4) { throw "Row needs key|en|mr|hi: $line" }
    [void]$sb.AppendLine("  <data name=`"$(Esc $p[0])`" xml:space=`"preserve`"><value>$(Esc $p[$langs[$file]])</value></data>")
  }
  [void]$sb.AppendLine('</root>')
  [System.IO.File]::WriteAllText((Join-Path $dir $file), $sb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
}
Write-Output 'generated'
