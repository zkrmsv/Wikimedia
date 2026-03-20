using DAL;
using Models;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using static Controllers.AccessControl;

public class MediasController : Controller
{
    private void InitSessionVariables()
    {
        if (Session["CurrentMediaId"] == null) Session["CurrentMediaId"] = 0;
        if (Session["CurrentMediaTitle"] == null) Session["CurrentMediaTitle"] = "";
        if (Session["Search"] == null) Session["Search"] = false;
        if (Session["SearchString"] == null) Session["SearchString"] = "";
        if (Session["SelectedCategory"] == null) Session["SelectedCategory"] = "";
        if (Session["Categories"] == null) Session["Categories"] = DB.Medias.MediasCategories();
        if (Session["SortByTitle"] == null) Session["SortByTitle"] = true;
        if (Session["SortAscending"] == null) Session["SortAscending"] = true;
        ValidateSelectedCategory();
    }

    private void ResetCurrentMediaInfo()
    {
        Session["CurrentMediaId"] = 0;
        Session["CurrentMediaTitle"] = "";
    }

    private void ValidateSelectedCategory()
    {
        if (Session["SelectedCategory"] != null)
        {
            var selectedCategory = (string)Session["SelectedCategory"];
            var Medias = DB.Medias.ToList().Where(c => c.Category == selectedCategory);
            if (Medias.Count() == 0)
                Session["SelectedCategory"] = "";
        }
    }

    public ActionResult GetMediasCategoriesList(bool forceRefresh = false)
    {
        try
        {
            InitSessionVariables();
            bool search = (bool)Session["Search"];
            if (search)
                return PartialView();
            return null;
        }
        catch (System.Exception ex)
        {
            return Content("Erreur interne" + ex.Message, "text/html");
        }
    }

    public ActionResult GetMedias(bool forceRefresh = false)
    {
        try
        {
            IEnumerable<Media> result = null;
            if (DB.Medias.HasChanged || forceRefresh)
            {
                InitSessionVariables();
                bool search = (bool)Session["Search"];
                string searchString = (string)Session["SearchString"];

                if (search)
                {
                    result = DB.Medias.ToList().Where(c => c.Title.ToLower().Contains(searchString)).OrderBy(c => c.Title);
                    string SelectedCategory = (string)Session["SelectedCategory"];
                    if (SelectedCategory != "")
                        result = result.Where(c => c.Category == SelectedCategory);
                }
                else
                    result = DB.Medias.ToList();

                if ((bool)Session["SortAscending"])
                {
                    if ((bool)Session["SortByTitle"])
                        result = result.OrderBy(c => c.Title);
                    else
                        result = result.OrderBy(c => c.PublishDate);
                }
                else
                {
                    if ((bool)Session["SortByTitle"])
                        result = result.OrderByDescending(c => c.Title);
                    else
                        result = result.OrderByDescending(c => c.PublishDate);
                }
                return PartialView(result);
            }
            return null;
        }
        catch (System.Exception ex)
        {
            return Content("Erreur interne" + ex.Message, "text/html");
        }
    }

    [UserAccess(Models.Access.View)]
    public ActionResult List()
    {
        ResetCurrentMediaInfo();
        return View();
    }

    public ActionResult ToggleSearch()
    {
        if (Session["Search"] == null) Session["Search"] = false;
        Session["Search"] = !(bool)Session["Search"];
        return RedirectToAction("List");
    }

    public ActionResult SortByTitle()
    {
        Session["SortByTitle"] = true;
        return RedirectToAction("List");
    }

    public ActionResult ToggleSort()
    {
        Session["SortAscending"] = !(bool)Session["SortAscending"];
        return RedirectToAction("List");
    }

    public ActionResult SortByDate()
    {
        Session["SortByTitle"] = false;
        return RedirectToAction("List");
    }

    public ActionResult SetSearchString(string value)
    {
        Session["SearchString"] = value.ToLower();
        return RedirectToAction("List");
    }

    public ActionResult SetSearchCategory(string value)
    {
        Session["SelectedCategory"] = value;
        return RedirectToAction("List");
    }

    public ActionResult About()
    {
        return View();
    }

    [UserAccess(Models.Access.View)]
    public ActionResult Details(int id)
    {
        Session["CurrentMediaId"] = id;
        Media Media = DB.Medias.Get(id);
        if (Media != null)
        {
            Session["CurrentMediaTitle"] = Media.Title;
            return View(Media);
        }
        return RedirectToAction("List");
    }

    [UserAccess(Models.Access.Write)]
    public ActionResult Create()
    {
        return View(new Media());
    }

    [HttpPost]
    [ValidateAntiForgeryToken()]
    [UserAccess(Models.Access.Write)]
    public ActionResult Create(Media Media)
    {
        // B - Assigner l'usager connecté comme créateur
        Media.OwnerId = Models.User.ConnectedUser.Id;

        DB.Medias.Add(Media);
        return RedirectToAction("List");
    }

    [UserAccess(Models.Access.Write)]
    public ActionResult Edit()
    {
        int id = Session["CurrentMediaId"] != null ? (int)Session["CurrentMediaId"] : 0;
        if (id != 0)
        {
            Media media = DB.Medias.Get(id);
            if (media == null) return RedirectToAction("List");

            // B.7 - Vérifier que c'est le créateur ou un admin
            var connectedUser = Models.User.ConnectedUser;
            if (media.OwnerId != connectedUser.Id && !connectedUser.IsAdmin)
                return RedirectToAction("List");

            return View(media);
        }
        return RedirectToAction("List");
    }

    [HttpPost]
    [ValidateAntiForgeryToken()]
    [UserAccess(Models.Access.Write)]
    public ActionResult Edit(Media Media)
    {
        int id = Session["CurrentMediaId"] != null ? (int)Session["CurrentMediaId"] : 0;
        Media storedMedia = DB.Medias.Get(id);
        if (storedMedia != null)
        {
            // B.7 - Vérifier que c'est le créateur ou un admin
            var connectedUser = Models.User.ConnectedUser;
            if (storedMedia.OwnerId != connectedUser.Id && !connectedUser.IsAdmin)
                return RedirectToAction("List");

            Media.Id = id;
            Media.PublishDate = storedMedia.PublishDate;
            Media.OwnerId = storedMedia.OwnerId;
            DB.Medias.Update(Media);
        }
        return RedirectToAction("Details/" + id);
    }

    [UserAccess(Models.Access.Write)]
    public ActionResult Delete()
    {
        int id = Session["CurrentMediaId"] != null ? (int)Session["CurrentMediaId"] : 0;
        if (id != 0)
        {
            Media media = DB.Medias.Get(id);
            if (media != null)
            {
                // B.7 - Vérifier que c'est le créateur ou un admin
                var connectedUser = Models.User.ConnectedUser;
                if (media.OwnerId != connectedUser.Id && !connectedUser.IsAdmin)
                    return RedirectToAction("List");

                DB.Medias.Delete(id);
            }
        }
        return RedirectToAction("List");
    }

    public JsonResult CheckConflict(string YoutubeId)
    {
        int id = Session["CurrentMediaId"] != null ? (int)Session["CurrentMediaId"] : 0;
        return Json(DB.Medias.ToList().Where(c => c.YoutubeId == YoutubeId && c.Id != id).Any(),
                    JsonRequestBehavior.AllowGet);
    }
}