
namespace Domain.Entities;

public record CustomerKyc
{
    public int Ptid { get; set; }
    public TimeSpan Create_dt { get; set; }
    public string Acct_holder_type { get; set; }
    public string Acct_no { get; set; }
    public string Acct_type { get; set; }
    public string Acct_name { get; set; }
    public string RC_Number { get; set; }
    public DateTime? Date_of_incorporation { get; set; }
    public string office_Address { get; set; }
    public string Email_Address1 { get; set; }
    public string Email_Address2 { get; set; }
    public string Email_Address3 { get; set; }
    public string Email_Address4 { get; set; }
    public string Mobile_No { get; set; }
    public string Telephone_No { get; set; }
    public string faxNo { get; set; }
    public string Nature_of_Business { get; set; }
    public string sector { get; set; }
    public string Industry { get; set; }
    public string NEPC_number { get; set; }
    public string ID_Type { get; set; }
    public string ID_Number { get; set; }
    public string ID_place_of_issue { get; set; }
    public string ID_issuing_authority { get; set; }
    public DateTime? ID_expiry_Date { get; set; }
    public string state_of_origin { get; set; }
    public string Local_Govt_Area { get; set; }
    public string Home_town { get; set; }
    public string home_address { get; set; }
    public DateTime? Date_of_birth { get; set; }
    public string Mother_maiden_name { get; set; }
    public string Occupation { get; set; }
    public string Nationality { get; set; }
    public string Country { get; set; }
    public string Cerpac_ResidentPermit { get; set; }
    public string Cerpac_ID_Number { get; set; }
    public string Cerpac_place_of_issue { get; set; }
    public string Cerpac_issuing_authority { get; set; }
    public string visa_number { get; set; }
    public DateTime? Arrival_date { get; set; }
    public DateTime? Permit_valid_from { get; set; }
    public DateTime? Permit_valid_to { get; set; }
    public string Foreign_address1 { get; set; }
    public string Foreign_address2 { get; set; }
    public string empl_id { get; set; }
    public DateTime? ID_date_of_issue { get; set; }
    public string id_others_description { get; set; }
    public string address_city { get; set; }
    public string address_state { get; set; }
    public DateTime? last_update_dt { get; set; }
    public string occp_code { get; set; }
    public string business_code { get; set; }
    public string sex { get; set; }
    public string first_name { get; set; }
    public string last_name { get; set; }
    public string overidder_id { get; set; }
}
